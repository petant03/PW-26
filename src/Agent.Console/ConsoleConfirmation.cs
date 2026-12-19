using Agent.Core.Agent;

namespace Agent.Console;

/// <summary>Conferma da terminale: mostra tool e argomenti e aspetta "s" o "n".</summary>
public sealed class ConsoleConfirmation : IConfirmationHandler
{
    public Task<ConfirmationDecision> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken = default)
    {
        System.Console.WriteLine();
        System.Console.WriteLine($"  >> CONFERMA RICHIESTA: {request.ToolName}");
        System.Console.WriteLine($"     argomenti: {request.ArgumentsJson}");
        System.Console.Write("     Eseguire? [s/N] ");
        var answer = System.Console.ReadLine()?.Trim().ToLowerInvariant();
        return Task.FromResult(answer is "s" or "si" or "sì" ? ConfirmationDecision.Approve : ConfirmationDecision.Deny);
    }
}
