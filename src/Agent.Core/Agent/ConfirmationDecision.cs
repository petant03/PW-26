namespace Agent.Core.Agent;

/// <summary>Risposta dell'utente a una richiesta di conferma.</summary>
public sealed record ConfirmationDecision(bool Approved)
{
    public static ConfirmationDecision Approve { get; } = new(true);

    public static ConfirmationDecision Deny { get; } = new(false);
}
