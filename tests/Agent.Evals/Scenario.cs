namespace Agent.Evals;

/// <summary>Come risponde l'utente simulato alle richieste di conferma di una scrittura.</summary>
public enum ConfirmationPolicy { Approve, Deny }

/// <summary>
/// Uno scenario di prova: richiesta in linguaggio naturale, esito atteso (a parole, per il report) e controlli automatici.
/// I controlli guardano i fatti (quali tool, quali esiti), non il testo libero del modello.
/// </summary>
public sealed record Scenario(
    int Number,
    string Title,
    string Role,
    IReadOnlyList<string> Turns,
    string Expected,
    IReadOnlyList<Check> Checks,
    ConfirmationPolicy Confirmation = ConfirmationPolicy.Approve,
    string? FailingTool = null);
