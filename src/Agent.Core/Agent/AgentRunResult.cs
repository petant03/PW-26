using Agent.Core.Llm;

namespace Agent.Core.Agent;

/// <summary>Esito di una richiesta dell'utente.</summary>
public sealed record AgentRunResult
{
    public required StopReason StopReason { get; init; }

    /// <summary>Testo da mostrare all'utente; vuoto se il ciclo si è fermato senza una risposta.</summary>
    public string FinalMessage { get; init; } = string.Empty;

    /// <summary>Dettaglio tecnico per <see cref="StopReason.ModelFailure"/>.</summary>
    public string? Error { get; init; }

    /// <summary>Messaggi nati in questa richiesta (utente, assistente, risultati dei tool): chi chiama li aggiunge alla cronologia.</summary>
    public required IReadOnlyList<ChatMessage> NewMessages { get; init; }

    public required IReadOnlyList<AgentStep> Steps { get; init; }

    public required TokenUsage TotalUsage { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public required TimeSpan Duration { get; init; }
}
