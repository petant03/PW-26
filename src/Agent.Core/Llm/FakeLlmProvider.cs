namespace Agent.Core.Llm;

/// <summary>Modello finto per i test: restituisce risposte preparate in ordine e ricorda le richieste ricevute.</summary>
public sealed class FakeLlmProvider(IEnumerable<LlmResponse> script) : ILlmProvider
{
    private readonly Queue<LlmResponse> _script = new(script);
    private readonly List<LlmRequest> _requests = [];

    public string ModelName => "fake";

    public IReadOnlyList<LlmRequest> Requests => _requests;

    public Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        _requests.Add(request);
        if (!_script.TryDequeue(out var response))
            throw new InvalidOperationException($"FakeLlmProvider script exhausted: unexpected call number {_requests.Count}.");
        return Task.FromResult(response);
    }

    /// <summary>Risposta finale di testo.</summary>
    public static LlmResponse Text(string content, int promptTokens = 10, int completionTokens = 5) => new()
    {
        Message = ChatMessage.Assistant(content),
        FinishReason = LlmFinishReason.Stop,
        Usage = new TokenUsage(promptTokens, completionTokens)
    };

    /// <summary>Risposta che chiede uno o più tool nello stesso turno.</summary>
    public static LlmResponse Calls(params ToolCallRequest[] calls) => new()
    {
        Message = ChatMessage.Assistant(string.Empty, calls),
        FinishReason = LlmFinishReason.ToolCalls,
        Usage = new TokenUsage(10, 5)
    };

    public static ToolCallRequest Call(string id, string name, string argumentsJson = "{}") => new(id, name, argumentsJson);
}
