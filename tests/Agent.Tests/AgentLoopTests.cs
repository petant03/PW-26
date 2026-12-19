using System.Text.Json;
using Agent.Core.Agent;
using Agent.Core.Llm;
using Agent.Core.Mcp;
using Agent.Tests.Support;
using static Agent.Core.Llm.FakeLlmProvider;
using static Agent.Tests.Support.FakeMcpToolClient;

namespace Agent.Tests;

public class AgentLoopTests
{
    private const string Args = """{"id":1}""";

    private static AgentLoop CreateLoop(ILlmProvider llm, IMcpToolClient tools, IConfirmationHandler confirmation, int maxIterations = 8) =>
        new(llm, tools, confirmation, new AgentOptions { SystemPrompt = "system prompt", MaxIterations = maxIterations }, TimeProvider.System);

    private static FakeMcpToolClient StandardTools() =>
        new FakeMcpToolClient().WithTool("read_things", readOnly: true, Ok("[1]")).WithTool("write_things", readOnly: false, Ok("""{"id":9}"""));

    private static string ErrorCode(string json) => JsonDocument.Parse(json).RootElement.GetProperty("error").GetString()!;

    [Fact]
    public async Task DirectAnswer_CompletesWithoutTools()
    {
        var llm = new FakeLlmProvider([Text("Ciao!", 100, 20)]);
        var loop = CreateLoop(llm, StandardTools(), new ScriptedConfirmation(true));

        var result = await loop.RunAsync([], "salve");

        Assert.Equal(StopReason.Completed, result.StopReason);
        Assert.Equal("Ciao!", result.FinalMessage);
        Assert.Equal([ChatRole.User, ChatRole.Assistant], result.NewMessages.Select(m => m.Role));
        Assert.Equal(new TokenUsage(100, 20), result.TotalUsage);
        Assert.Single(result.Steps);
    }

    [Fact]
    public async Task Request_StartsWithTheSystemPromptThenHistoryThenTheNewMessage()
    {
        var llm = new FakeLlmProvider([Text("ok")]);
        var loop = CreateLoop(llm, StandardTools(), new ScriptedConfirmation(true));

        await loop.RunAsync([ChatMessage.User("prima"), ChatMessage.Assistant("risposta")], "adesso");

        var request = Assert.Single(llm.Requests);
        Assert.Equal(["system prompt", "prima", "risposta", "adesso"], request.Messages.Select(m => m.Content));
        Assert.Equal(["read_things", "write_things"], request.Tools.Select(t => t.Name).Order());
    }

    [Fact]
    public async Task LongHistory_IsTrimmedBeforeBeingSentToTheModel()
    {
        var history = Enumerable.Range(1, 10).SelectMany(i => new[] { ChatMessage.User($"d{i}"), ChatMessage.Assistant($"r{i}") }).ToList();
        var llm = new FakeLlmProvider([Text("ok")]);
        var options = new AgentOptions { SystemPrompt = "system prompt", MaxHistoryTurns = 2 };
        var loop = new AgentLoop(llm, StandardTools(), new ScriptedConfirmation(true), options, TimeProvider.System);

        await loop.RunAsync(history, "nuova");

        Assert.Equal(["system prompt", "d9", "r9", "d10", "r10", "nuova"], llm.Requests[0].Messages.Select(m => m.Content));
    }

    [Fact]
    public async Task ReadTool_RunsWithoutConfirmationAndItsResultReachesTheModel()
    {
        var tools = StandardTools();
        var confirmation = new ScriptedConfirmation(true);
        var llm = new FakeLlmProvider([Calls(Call("c1", "read_things", Args)), Text("Trovato 1 elemento")]);
        var loop = CreateLoop(llm, tools, confirmation);

        var result = await loop.RunAsync([], "cerca");

        Assert.Equal(StopReason.Completed, result.StopReason);
        Assert.Empty(confirmation.Requests);
        Assert.Equal([("read_things", Args)], tools.Calls);
        var toolMessage = llm.Requests[1].Messages.Last();
        Assert.Equal(ChatRole.Tool, toolMessage.Role);
        Assert.Equal("c1", toolMessage.ToolCallId);
        Assert.Equal("[1]", toolMessage.Content);
        Assert.Equal(2, result.Steps.OfType<ModelStep>().Count());
        Assert.Equal(ToolOutcome.Success, Assert.Single(result.Steps.OfType<ToolStep>()).Outcome);
    }

    [Fact]
    public async Task HugeToolResult_IsClippedForTheModelButKeptWholeInTheStep()
    {
        var huge = new string('x', 20_000);
        var tools = new FakeMcpToolClient().WithTool("read_things", readOnly: true, Ok(huge));
        var llm = new FakeLlmProvider([Calls(Call("c1", "read_things")), Text("ok")]);
        var options = new AgentOptions { SystemPrompt = "s", MaxToolResultChars = 1000 };
        var loop = new AgentLoop(llm, tools, new ScriptedConfirmation(true), options, TimeProvider.System);

        var result = await loop.RunAsync([], "cerca");

        var seenByModel = llm.Requests[1].Messages.Last().Content;
        Assert.StartsWith(new string('x', 1000), seenByModel);
        Assert.Contains("TRUNCATED: 19000", seenByModel);
        Assert.True(seenByModel.Length < 1300);
        Assert.Equal(20_000, result.Steps.OfType<ToolStep>().Single().Result.Length);
    }

    [Fact]
    public async Task WriteTool_AsksTheUserFirstAndRunsWhenApproved()
    {
        var tools = StandardTools();
        var confirmation = new ScriptedConfirmation(true);
        var llm = new FakeLlmProvider([Calls(Call("c1", "write_things", Args)), Text("Fatto")]);
        var loop = CreateLoop(llm, tools, confirmation);

        var result = await loop.RunAsync([], "crea");

        Assert.Equal(StopReason.Completed, result.StopReason);
        var asked = Assert.Single(confirmation.Requests);
        Assert.Equal("write_things", asked.ToolName);
        Assert.Equal(Args, asked.ArgumentsJson);
        Assert.Single(tools.Calls);
        Assert.True(Assert.Single(result.Steps.OfType<ToolStep>()).NeededConfirmation);
    }

    [Fact]
    public async Task TimeSpentWaitingForTheUser_IsNotCountedAsToolTime()
    {
        var clock = new SteppingTimeProvider();
        var tools = StandardTools();
        var llm = new FakeLlmProvider([Calls(Call("c1", "write_things", Args)), Text("ok")]);
        var slowUser = new AdvancingConfirmation(clock, TimeSpan.FromSeconds(30));
        var loop = new AgentLoop(llm, tools, slowUser, new AgentOptions { SystemPrompt = "s" }, clock);

        var result = await loop.RunAsync([], "crea");

        Assert.True(result.Steps.OfType<ToolStep>().Single().Duration < TimeSpan.FromSeconds(1));
        Assert.True(result.Duration >= TimeSpan.FromSeconds(30));
    }

    private sealed class SteppingTimeProvider : TimeProvider
    {
        private long _ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        public void Advance(TimeSpan by) => _ticks += by.Ticks;
    }

    private sealed class AdvancingConfirmation(SteppingTimeProvider clock, TimeSpan wait) : IConfirmationHandler
    {
        public Task<ConfirmationDecision> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken = default)
        {
            clock.Advance(wait);
            return Task.FromResult(ConfirmationDecision.Approve);
        }
    }

    [Fact]
    public async Task WriteTool_DeniedIsNeverExecutedAndTheModelGetsOneLastTurnWithoutTools()
    {
        var tools = StandardTools();
        var llm = new FakeLlmProvider([Calls(Call("c1", "write_things", Args)), Text("Non ho eseguito l'azione")]);
        var loop = CreateLoop(llm, tools, new ScriptedConfirmation(false));

        var result = await loop.RunAsync([], "crea");

        Assert.Equal(StopReason.ConfirmationDenied, result.StopReason);
        Assert.Equal("Non ho eseguito l'azione", result.FinalMessage);
        Assert.Empty(tools.Calls);
        Assert.Equal(ToolOutcome.Denied, Assert.Single(result.Steps.OfType<ToolStep>()).Outcome);
        Assert.Equal("USER_DENIED", ErrorCode(llm.Requests[1].Messages.Last().Content));
        Assert.NotEmpty(llm.Requests[0].Tools);
        Assert.Empty(llm.Requests[1].Tools);
        Assert.Equal(new TokenUsage(20, 10), result.TotalUsage);
        Assert.Equal(ChatRole.Assistant, result.NewMessages.Last().Role);
    }

    [Fact]
    public async Task Denial_SkipsTheRemainingCallsButEveryCallGetsAResult()
    {
        var tools = StandardTools();
        var llm = new FakeLlmProvider([
            Calls(Call("c1", "write_things", Args), Call("c2", "read_things"), Call("c3", "write_things", Args)),
            Text("Annullato")]);
        var loop = CreateLoop(llm, tools, new ScriptedConfirmation(false));

        var result = await loop.RunAsync([], "crea");

        Assert.Empty(tools.Calls);
        Assert.Equal([ToolOutcome.Denied, ToolOutcome.Skipped, ToolOutcome.Skipped], result.Steps.OfType<ToolStep>().Select(s => s.Outcome));
        var toolMessages = llm.Requests[1].Messages.Where(m => m.Role == ChatRole.Tool).ToList();
        Assert.Equal(["c1", "c2", "c3"], toolMessages.Select(m => m.ToolCallId));
    }

    [Fact]
    public async Task ToolNotOffered_IsAnsweredWithoutConfirmationOrServerCall()
    {
        var tools = StandardTools();
        var confirmation = new ScriptedConfirmation(true);
        var llm = new FakeLlmProvider([Calls(Call("c1", "delete_everything")), Text("Non posso")]);
        var loop = CreateLoop(llm, tools, confirmation);

        var result = await loop.RunAsync([], "cancella tutto");

        Assert.Empty(confirmation.Requests);
        Assert.Empty(tools.Calls);
        var message = llm.Requests[1].Messages.Last().Content;
        Assert.Equal("TOOL_UNAVAILABLE", ErrorCode(message));
        Assert.Contains("read_things", message);
        Assert.Equal(StopReason.Completed, result.StopReason);
    }

    [Fact]
    public async Task ToolError_GoesBackToTheModelWhichCanCorrectItself()
    {
        var error = new ToolCallResult(ToolOutcome.ToolError, """{"error":"VALIDATION_ERROR","message":"date must be yyyy-MM-dd"}""");
        var tools = new FakeMcpToolClient().WithTool("read_things", readOnly: true, error, Ok("[1]"));
        var llm = new FakeLlmProvider([
            Calls(Call("c1", "read_things", """{"date":"oggi"}""")),
            Calls(Call("c2", "read_things", """{"date":"2026-10-23"}""")),
            Text("Ecco")]);
        var loop = CreateLoop(llm, tools, new ScriptedConfirmation(true));

        var result = await loop.RunAsync([], "cerca");

        Assert.Equal(StopReason.Completed, result.StopReason);
        Assert.Equal(2, tools.Calls.Count);
        Assert.Equal([ToolOutcome.ToolError, ToolOutcome.Success], result.Steps.OfType<ToolStep>().Select(s => s.Outcome));
        Assert.Contains("yyyy-MM-dd", llm.Requests[1].Messages.Last().Content);
    }

    [Fact]
    public async Task IterationLimit_StopsAModelThatNeverAnswers()
    {
        var tools = StandardTools();
        var script = Enumerable.Range(0, 10).Select(i => Calls(Call($"c{i}", "read_things")));
        var llm = new FakeLlmProvider(script);
        var loop = CreateLoop(llm, tools, new ScriptedConfirmation(true), maxIterations: 3);

        var result = await loop.RunAsync([], "cerca");

        Assert.Equal(StopReason.IterationLimit, result.StopReason);
        Assert.Equal(3, llm.Requests.Count);
        Assert.Equal(3, tools.Calls.Count);
    }

    [Fact]
    public async Task ProviderFailure_IsAStopReasonNotAnException()
    {
        var loop = CreateLoop(new ThrowingProvider(new HttpRequestException("connection refused")), StandardTools(), new ScriptedConfirmation(true));

        var result = await loop.RunAsync([], "ciao");

        Assert.Equal(StopReason.ModelFailure, result.StopReason);
        Assert.Contains("connection refused", result.Error);
        Assert.Equal([ChatRole.User], result.NewMessages.Select(m => m.Role));
    }

    [Fact]
    public async Task TruncatedAnswer_StopsInsteadOfActingOnIt()
    {
        var truncated = new LlmResponse { Message = ChatMessage.Assistant("tagli"), FinishReason = LlmFinishReason.Length };
        var tools = StandardTools();
        var loop = CreateLoop(new FakeLlmProvider([truncated]), tools, new ScriptedConfirmation(true));

        var result = await loop.RunAsync([], "ciao");

        Assert.Equal(StopReason.ModelFailure, result.StopReason);
        Assert.Empty(tools.Calls);
    }

    [Fact]
    public async Task CallerCancellation_IsNotSwallowed()
    {
        var loop = CreateLoop(new ThrowingProvider(new OperationCanceledException()), StandardTools(), new ScriptedConfirmation(true));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => loop.RunAsync([], "ciao", cancellationToken: cts.Token));
    }

    [Fact]
    public async Task Progress_ReportsEveryStepInOrder()
    {
        var reported = new List<AgentStep>();
        var llm = new FakeLlmProvider([Calls(Call("c1", "read_things")), Text("ok")]);
        var loop = CreateLoop(llm, StandardTools(), new ScriptedConfirmation(true));

        var result = await loop.RunAsync([], "cerca", new SyncProgress(reported.Add));

        Assert.Equal([typeof(ModelStep), typeof(ToolStep), typeof(ModelStep)], reported.Select(s => s.GetType()));
        Assert.Equal(reported, result.Steps);
    }

    private sealed class ThrowingProvider(Exception exception) : ILlmProvider
    {
        public string ModelName => "throwing";

        public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default) => throw exception;
    }

    private sealed class SyncProgress(Action<AgentStep> report) : IProgress<AgentStep>
    {
        public void Report(AgentStep value) => report(value);
    }
}
