using Agent.Core.Agent;
using Agent.Core.Llm;
using Agent.Core.Mcp;
using Web.App.Services;

namespace Web.Tests.Support;

/// <summary>Esecutore finto: il test decide che cosa succede durante la richiesta (passi, conferma, attesa, errori).</summary>
public sealed class FakeAgentRunner(Func<AgentRunRequest, IConfirmationHandler, IProgress<AgentStep>, CancellationToken, Task<AgentRunResult>> behaviour) : IAgentRunner
{
    public List<AgentRunRequest> Requests { get; } = [];

    public Task<AgentRunResult> RunAsync(AgentRunRequest request, IConfirmationHandler confirmation, IProgress<AgentStep> progress, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return behaviour(request, confirmation, progress, cancellationToken);
    }

    public static AgentRunResult Result(StopReason reason, string finalMessage, string? error = null, IReadOnlyList<ChatMessage>? newMessages = null) => new()
    {
        StopReason = reason,
        FinalMessage = finalMessage,
        Error = error,
        NewMessages = newMessages ?? [ChatMessage.User("q"), ChatMessage.Assistant(finalMessage)],
        Steps = [],
        TotalUsage = new TokenUsage(100, 20),
        StartedAt = DateTimeOffset.UtcNow,
        Duration = TimeSpan.FromSeconds(2)
    };

    public static FakeAgentRunner Answering(string text) =>
        new((_, _, _, _) => Task.FromResult(Result(StopReason.Completed, text)));

    public static ToolStep WriteStep(ToolOutcome outcome = ToolOutcome.Success) =>
        new(1, "schedule_intervention", """{"intervention_id":1}""", outcome, "{}", true, TimeSpan.FromMilliseconds(40), DateTimeOffset.UtcNow);
}
