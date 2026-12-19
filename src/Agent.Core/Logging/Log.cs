namespace Agent.Core.Logging;

/// <summary>Una riga della tabella <c>Logs</c>: una richiesta dell'utente (<see cref="LogKinds.Run"/>), una chiamata al modello o una richiesta di tool.</summary>
public class Log
{
    public int Id { get; set; }

    /// <summary>Raggruppa le righe di una stessa richiesta dell'utente.</summary>
    public string RunId { get; set; } = string.Empty;

    /// <summary>Raggruppa le richieste di una stessa conversazione.</summary>
    public string SessionId { get; set; } = string.Empty;

    public DateTimeOffset TimestampUtc { get; set; }

    public string Kind { get; set; } = string.Empty;

    public int Iteration { get; set; }

    /// <summary>Ruolo simulato dell'utente.</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>Modello (righe Run e Model) o tool (righe Tool).</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Motivo di fine (Model), esito (Tool) o motivo di arresto (Run).</summary>
    public string Outcome { get; set; } = string.Empty;

    /// <summary>Argomenti passati al tool.</summary>
    public string? Arguments { get; set; }

    /// <summary>Messaggio dell'utente (Run), testo del modello (Model) o risultato (Tool).</summary>
    public string? Content { get; set; }

    /// <summary>Ragionamento del modello, se esposto; per l'analisi, mai rimandato al modello.</summary>
    public string? Reasoning { get; set; }

    public int PromptTokens { get; set; }

    public int CompletionTokens { get; set; }

    public int DurationMs { get; set; }

    public bool NeededConfirmation { get; set; }
}
