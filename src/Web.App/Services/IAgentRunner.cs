using Agent.Core.Agent;
using Agent.Core.Llm;
using Crm.Shared;

namespace Web.App.Services;

/// <summary>Una richiesta dell'utente all'agente, con la cronologia della conversazione.</summary>
public sealed record AgentRunRequest(UserRole Role, string SessionId, IReadOnlyList<ChatMessage> History, string UserMessage);

/// <summary>Esegue una richiesta dell'utente: confine tra l'interfaccia e l'harness, sostituibile nei test.</summary>
public interface IAgentRunner
{
    /// <summary>Gli errori di rete verso server MCP e modello arrivano come eccezioni; quelli del modello durante il ciclo come <see cref="StopReason.ModelFailure"/>.</summary>
    Task<AgentRunResult> RunAsync(
        AgentRunRequest request, IConfirmationHandler confirmation, IProgress<AgentStep> progress, CancellationToken cancellationToken);
}
