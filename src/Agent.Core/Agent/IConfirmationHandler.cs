namespace Agent.Core.Agent;

/// <summary>Chi chiede conferma all'utente: una finestra in Blazor, una domanda in console, una risposta preparata nei test.</summary>
public interface IConfirmationHandler
{
    /// <summary>Attende la decisione dell'utente. Il rifiuto è un esito normale, non un'eccezione.</summary>
    Task<ConfirmationDecision> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken = default);
}
