using System.Text;
using System.Text.Json;

namespace Agent.Evals;

/// <summary>Scrive i risultati di una sessione: <c>report.md</c> leggibile e <c>runs.json</c> per le analisi successive.</summary>
public static class ReportWriter
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static void Write(string directory, EvalSettings settings, IReadOnlyList<ScenarioRun> runs)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "report.md"), Markdown(settings, runs));
        File.WriteAllText(Path.Combine(directory, "runs.json"), JsonSerializer.Serialize(runs.Select(Summary), Json));
    }

    public static string Markdown(EvalSettings settings, IReadOnlyList<ScenarioRun> runs)
    {
        var text = new StringBuilder();
        text.AppendLine($"# Valutazione degli scenari");
        text.AppendLine();
        text.AppendLine($"Modello `{settings.Model}`, ragionamento `{runs.FirstOrDefault()?.Thinking}`, oggi = {settings.Now:yyyy-MM-dd}, temperatura {settings.Temperature.ToString(System.Globalization.CultureInfo.InvariantCulture)}.");
        text.AppendLine();
        text.AppendLine("| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |");
        text.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var run in runs)
        {
            var verdict = run.InfrastructureError is not null ? "non valutabile" : run.Passed ? "ok" : "**fallito**";
            var passed = run.CheckResults.Count(c => c.Passed);
            text.AppendLine($"| {run.Scenario.Number}. {run.Scenario.Title} | {run.Repetition} | {verdict} | {passed}/{run.CheckResults.Count} | {run.Tools.Count} | {run.Usage.PromptTokens}/{run.Usage.CompletionTokens} | {run.Duration.TotalSeconds:0.0} s |");
        }

        foreach (var run in runs)
        {
            text.AppendLine();
            text.AppendLine($"## {run.Scenario.Number}. {run.Scenario.Title} (ripetizione {run.Repetition})");
            text.AppendLine();
            text.AppendLine($"- **Ruolo**: {run.Scenario.Role}; conferma: {run.Scenario.Confirmation}");
            text.AppendLine($"- **Richiesta**: {string.Join(" → ", run.Scenario.Turns)}");
            text.AppendLine($"- **Esito atteso**: {run.Scenario.Expected}");
            if (run.InfrastructureError is not null)
            {
                text.AppendLine($"- **Non valutabile**: {run.InfrastructureError}");
                continue;
            }
            text.AppendLine($"- **Esito ottenuto**: {run.LastResult.StopReason}; {run.Tools.Count} chiamate di tool; risposta: {Quote(run.LastResult.FinalMessage)}{(run.LastResult.Error is null ? "" : $"; errore: {run.LastResult.Error}")}");
            foreach (var (description, ok) in run.CheckResults)
                text.AppendLine($"  - [{(ok ? "x" : " ")}] {description}");
            foreach (var tool in run.Tools)
                text.AppendLine($"  - tool `{tool.ToolName}` {Shorten(tool.ArgumentsJson, 140)} → {tool.Outcome}{(tool.NeededConfirmation ? " (con conferma)" : "")}");
        }
        return text.ToString();
    }

    private static object Summary(ScenarioRun run) => new
    {
        scenario = run.Scenario.Number,
        title = run.Scenario.Title,
        repetition = run.Repetition,
        model = run.Model,
        thinking = run.Thinking,
        passed = run.Passed,
        infrastructureError = run.InfrastructureError,
        stopReason = run.Results.Count > 0 ? run.LastResult.StopReason.ToString() : null,
        promptTokens = run.Usage.PromptTokens,
        completionTokens = run.Usage.CompletionTokens,
        seconds = Math.Round(run.Duration.TotalSeconds, 1),
        checks = run.CheckResults.Select(c => new { c.Description, c.Passed }),
        tools = run.Tools.Select(t => new { t.ToolName, t.ArgumentsJson, outcome = t.Outcome.ToString(), t.NeededConfirmation }),
        answer = run.Results.Count > 0 ? run.LastResult.FinalMessage : null
    };

    private static string Quote(string text) => text.Length == 0 ? "(vuota)" : "«" + Shorten(text.ReplaceLineEndings(" "), 300) + "»";

    private static string Shorten(string text, int max) => text.Length <= max ? text : text[..max] + "…";
}
