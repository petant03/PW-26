using Agent.Core.Llm;

namespace Agent.Core.Agent;

/// <summary>Limiti e impostazioni del ciclo.</summary>
public sealed class AgentOptions
{
    public required string SystemPrompt { get; init; }

    /// <summary>Massimo di chiamate al modello per richiesta dell'utente: ferma i giri a vuoto.</summary>
    public int MaxIterations { get; init; } = 8;

    /// <summary>Quanti scambi precedenti (utente → risposta finale) restano nella cronologia inviata al modello.</summary>
    public int MaxHistoryTurns { get; init; } = 6;

    /// <summary>Tetto stimato in token per la cronologia precedente; il resto del contesto serve a prompt, tool e risultati.</summary>
    public int MaxHistoryTokens { get; init; } = 6000;

    /// <summary>Lunghezza massima di un risultato di tool inviato al modello: oltre, viene tagliato con un avviso. Un elenco lungo non deve riempire da solo il contesto.</summary>
    public int MaxToolResultChars { get; init; } = 10000;

    public LlmOptions Llm { get; init; } = new();
}
