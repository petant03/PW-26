namespace Web.App.Confirmation;

/// <summary>Testo italiano mostrato nella finestra di conferma: titolo, effetto previsto e parametri leggibili.</summary>
public sealed record ConfirmationView(string Title, string Effect, IReadOnlyList<ConfirmationField> Fields);

public sealed record ConfirmationField(string Label, string Value);
