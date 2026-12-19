namespace Agent.Core.Logging;

/// <summary>Contesto di una richiesta, per il log: ciò che il risultato del ciclo non sa.</summary>
public sealed record AgentRunInfo(string SessionId, string Role, string ModelName, string UserMessage)
{
    public string RunId { get; init; } = Guid.NewGuid().ToString("N");
}
