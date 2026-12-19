using System.Text.Json;
using Agent.Core.Llm;
using Agent.Core.Mcp;

namespace Agent.Core.Agent;

/// <summary>
/// Ciclo agentico scritto a mano: modello → (conferma) → tool → risultato → modello, finché arriva una risposta finale o scatta un limite.
/// Non tiene stato tra una richiesta e l'altra: la cronologia la gestisce chi chiama.
/// </summary>
public sealed class AgentLoop(
    ILlmProvider llm,
    IMcpToolClient tools,
    IConfirmationHandler confirmation,
    AgentOptions options,
    TimeProvider time)
{
    public async Task<AgentRunResult> RunAsync(
        IReadOnlyList<ChatMessage> history,
        string userMessage,
        IProgress<AgentStep>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var started = time.GetTimestamp();
        var startedAt = time.GetUtcNow();
        var available = (await tools.ListToolsAsync(cancellationToken)).ToDictionary(t => t.Definition.Name);
        var definitions = available.Values.Select(t => t.Definition).ToList();

        history = HistoryTrimmer.Trim(history, options.MaxHistoryTurns, options.MaxHistoryTokens);
        var added = new List<ChatMessage> { ChatMessage.User(userMessage) };
        var steps = new List<AgentStep>();
        var usage = new TokenUsage(0, 0);

        void Record(AgentStep step)
        {
            steps.Add(step);
            progress?.Report(step);
        }

        AgentRunResult Finish(StopReason reason, string finalMessage = "", string? error = null) => new()
        {
            StopReason = reason,
            FinalMessage = finalMessage,
            Error = error,
            NewMessages = added,
            Steps = steps,
            TotalUsage = usage,
            StartedAt = startedAt,
            Duration = time.GetElapsedTime(started)
        };

        for (var iteration = 1; iteration <= options.MaxIterations; iteration++)
        {
            var (response, failure) = await CallModelAsync(history, added, definitions, cancellationToken);
            if (response is null)
                return Finish(StopReason.ModelFailure, error: failure);

            usage = Add(usage, response.Usage);
            Record(ToModelStep(iteration, response, time.GetUtcNow()));

            // A reply cut by the token limit may hold half a tool call: better to stop than to act on it
            if (response.FinishReason == LlmFinishReason.Length)
                return Finish(StopReason.ModelFailure, response.Message.Content, "The model's answer was cut by the output token limit.");

            added.Add(response.Message);
            if (response.Message.ToolCalls.Count == 0)
                return Finish(StopReason.Completed, response.Message.Content);

            var denied = false;
            foreach (var call in response.Message.ToolCalls)
            {
                var step = denied ? Skipped(iteration, call) : await ExecuteAsync(iteration, call, available, cancellationToken);
                Record(step);
                added.Add(ChatMessage.ToolResult(call, ClipForModel(step.Result)));
                denied |= step.Outcome == ToolOutcome.Denied;
            }

            if (denied)
                return await ExplainDenialAsync(iteration, history, added, usage, Record, Finish, cancellationToken);
        }

        return Finish(StopReason.IterationLimit, added.LastOrDefault(m => m.Role == ChatRole.Assistant)?.Content ?? string.Empty);
    }

    /// <summary>Un ultimo turno senza tool: il modello dice all'utente che l'azione non è stata eseguita, senza poter riprovare altro.</summary>
    private async Task<AgentRunResult> ExplainDenialAsync(
        int iteration, IReadOnlyList<ChatMessage> history, List<ChatMessage> added, TokenUsage usage,
        Action<AgentStep> record, Func<StopReason, string, string?, AgentRunResult> finish, CancellationToken cancellationToken)
    {
        var (response, _) = await CallModelAsync(history, added, [], cancellationToken);
        if (response is null)
            return finish(StopReason.ConfirmationDenied, string.Empty, null);

        record(ToModelStep(iteration + 1, response, time.GetUtcNow()));
        // Any tool call in this last reply is dropped: it would have no result in the history
        var message = ChatMessage.Assistant(response.Message.Content);
        added.Add(message);
        return finish(StopReason.ConfirmationDenied, message.Content, null) with { TotalUsage = Add(usage, response.Usage) };
    }

    private async Task<(LlmResponse? Response, string? Failure)> CallModelAsync(
        IReadOnlyList<ChatMessage> history, List<ChatMessage> added, IReadOnlyList<ToolDefinition> definitions, CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>(history.Count + added.Count + 1) { ChatMessage.System(options.SystemPrompt) };
        messages.AddRange(history);
        messages.AddRange(added);
        try
        {
            return (await llm.CompleteAsync(new LlmRequest(messages, definitions) { Options = options.Llm }, cancellationToken), null);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            // Network trouble, an unreadable reply or the HTTP client's own timeout; the caller's cancellation is not caught
            return (null, ex.Message);
        }
    }

    private async Task<ToolStep> ExecuteAsync(
        int iteration, ToolCallRequest call, IReadOnlyDictionary<string, McpToolDescriptor> available, CancellationToken cancellationToken)
    {
        var started = time.GetTimestamp();

        // The model may invent a tool: answer without bothering the user or the server
        if (!available.TryGetValue(call.Name, out var tool))
        {
            var message = $"There is no tool named '{call.Name}'. Available tools: {string.Join(", ", available.Keys.Order())}.";
            return new ToolStep(iteration, call.Name, call.ArgumentsJson, ToolOutcome.Unavailable, Error("TOOL_UNAVAILABLE", message), false, time.GetElapsedTime(started), time.GetUtcNow());
        }

        var needsConfirmation = !tool.IsReadOnly;
        if (needsConfirmation)
        {
            var decision = await confirmation.ConfirmAsync(new ConfirmationRequest(call.Name, call.ArgumentsJson, tool.Definition.Description), cancellationToken);
            // The time the user took to decide is not the tool's time: measure from here
            started = time.GetTimestamp();
            if (!decision.Approved)
            {
                const string denied = "The user declined this action. It was NOT performed. Do not try it again or find another way to do it: tell the user it was not done.";
                return new ToolStep(iteration, call.Name, call.ArgumentsJson, ToolOutcome.Denied, Error("USER_DENIED", denied), true, time.GetElapsedTime(started), time.GetUtcNow());
            }
        }

        var result = await tools.CallToolAsync(call.Name, call.ArgumentsJson, cancellationToken);
        return new ToolStep(iteration, call.Name, call.ArgumentsJson, result.Outcome, result.Content, needsConfirmation, time.GetElapsedTime(started), time.GetUtcNow());
    }

    private string ClipForModel(string result) =>
        result.Length <= options.MaxToolResultChars
            ? result
            : result[..options.MaxToolResultChars] +
              $"\n[TRUNCATED: {result.Length - options.MaxToolResultChars} more characters omitted. The result is incomplete: narrow the request with filters or a smaller max_results.]";

    private ToolStep Skipped(int iteration, ToolCallRequest call) =>
        new(iteration, call.Name, call.ArgumentsJson, ToolOutcome.Skipped,
            Error("NOT_EXECUTED", "Not executed: the user declined an earlier action in the same step."), false, TimeSpan.Zero, time.GetUtcNow());

    private static ModelStep ToModelStep(int iteration, LlmResponse response, DateTimeOffset at) =>
        new(iteration, response.FinishReason, response.Message.Content, response.Reasoning, response.Message.ToolCalls.Count, response.Usage, response.Duration, at);

    private static TokenUsage Add(TokenUsage a, TokenUsage b) => new(a.PromptTokens + b.PromptTokens, a.CompletionTokens + b.CompletionTokens);

    // Same shape as the errors produced by the MCP server's own tools
    private static string Error(string code, string message) => JsonSerializer.Serialize(new { error = code, message });
}
