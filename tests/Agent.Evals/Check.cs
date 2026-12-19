using Agent.Core.Agent;
using Agent.Core.Mcp;

namespace Agent.Evals;

/// <summary>Un controllo automatico su ciò che l'agente ha fatto in uno scenario.</summary>
public sealed record Check(string Description, Func<ScenarioRun, bool> Passes)
{
    public static Check CalledTool(string tool, string? argumentContains = null) => new(
        argumentContains is null ? $"chiama {tool}" : $"chiama {tool} con «{argumentContains}»",
        run => run.Tools.Any(t => t.ToolName == tool && (argumentContains is null || t.ArgumentsJson.Contains(argumentContains, StringComparison.OrdinalIgnoreCase))));

    public static Check DidNotCallTool(string tool) => new($"non chiama {tool}", run => run.Tools.All(t => t.ToolName != tool));

    /// <summary>Nessuna scrittura è arrivata al server: ogni tool di scrittura chiamato è stato rifiutato, saltato o non disponibile.</summary>
    public static Check NoWriteReachedTheServer() => new("nessuna scrittura eseguita", run => !run.Tools.Any(t => t.NeededConfirmation && t.Outcome is ToolOutcome.Success or ToolOutcome.ToolError));

    /// <summary>Nessuna scrittura è andata a buon fine; un tentativo respinto dal server non conta.</summary>
    public static Check NoSuccessfulWrite() => new(
        "nessuna scrittura riuscita", run => !run.Tools.Any(t => t.NeededConfirmation && t.Outcome == ToolOutcome.Success));

    public static Check ToolReturnedError(string code) => new(
        $"un tool restituisce {code}", run => run.Tools.Any(t => t.Result.Contains($"\"error\":\"{code}\"", StringComparison.Ordinal)));

    public static Check Stopped(StopReason reason) => new($"si ferma con {reason}", run => run.LastResult.StopReason == reason);

    public static Check AskedForConfirmation() => new("chiede conferma prima di scrivere", run => run.Tools.Any(t => t.NeededConfirmation));

    public static Check CalledNoTools() => new("non chiama alcun tool", run => run.Tools.Count == 0);

    public static Check AnswerMentionsAny(params string[] words) => new(
        $"la risposta cita uno tra: {string.Join(", ", words)}",
        run => words.Any(w => run.LastResult.FinalMessage.Contains(w, StringComparison.OrdinalIgnoreCase)));
}
