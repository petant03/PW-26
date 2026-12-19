namespace Agent.Core.Llm;

/// <summary>Risposta normalizzata del modello.</summary>
public sealed record LlmResponse
{
    public required ChatMessage Message { get; init; }

    public required LlmFinishReason FinishReason { get; init; }

    public TokenUsage Usage { get; init; } = new(0, 0);

    /// <summary>Ragionamento interno, se il modello lo espone: per il log, mai rimandato al modello.</summary>
    public string? Reasoning { get; init; }

    public TimeSpan Duration { get; init; }
}
