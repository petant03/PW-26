using Agent.Core.Agent;

namespace Agent.Tests.Support;

/// <summary>Conferma finta: risponde sempre allo stesso modo e ricorda cosa le è stato chiesto.</summary>
public sealed class ScriptedConfirmation(bool approve) : IConfirmationHandler
{
    public List<ConfirmationRequest> Requests { get; } = [];

    public Task<ConfirmationDecision> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken = default)
    {
        Requests.Add(request);
        return Task.FromResult(approve ? ConfirmationDecision.Approve : ConfirmationDecision.Deny);
    }
}
