using Agent.Core.Logging;
using Agent.Evals;

// Esecutore degli scenari: serve Ollama acceso e il server MCP già compilato (non va avviato a mano).
// Uso: dotnet run --project tests/Agent.Evals -- [--only 1,2] [--repeat 3] [--think on|off|default] [--temperature 0] [--model nome]
//                                              [--ollama url] [--server-dll percorso] [--out cartella] [--now 2026-10-23T08:00:00Z]
var options = ParseArguments(args);
string Option(string name, string fallback) => options.GetValueOrDefault(name, fallback);

var repoRoot = FindRepositoryRoot();
var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
var settings = new EvalSettings(
    ServerDll: Option("server-dll", Path.Combine(repoRoot, "src", "Crm.McpServer", "bin", "Debug", "net10.0", "Crm.McpServer.dll")),
    OllamaUrl: Option("ollama", "http://localhost:11434"),
    Model: Option("model", "ornith-1.5:9b"),
    Think: Option("think", "default") switch { "on" => true, "off" => false, _ => null },
    Now: DateTimeOffset.Parse(Option("now", "2026-10-23T08:00:00Z")),
    // Absolute: the server process starts in its own folder and must find the same database path
    OutputDirectory: Path.GetFullPath(Option("out", Path.Combine(repoRoot, "docs", "evals", stamp))),
    Temperature: double.Parse(Option("temperature", "0"), System.Globalization.CultureInfo.InvariantCulture),
    SeedBase: int.Parse(Option("seed-base", "0")));

if (!File.Exists(settings.ServerDll))
{
    Console.Error.WriteLine($"Server MCP non trovato: {settings.ServerDll}. Compila prima con: dotnet build src/Crm.McpServer");
    return 1;
}

var selected = Option("only", "") is { Length: > 0 } only ? only.Split(',').Select(int.Parse).ToHashSet() : null;
var scenarios = Scenarios.All.Where(s => selected is null || selected.Contains(s.Number)).ToList();
var repetitions = int.Parse(Option("repeat", "1"));

Directory.CreateDirectory(settings.OutputDirectory);
var logs = new AgentLogStore($"Data Source={Path.Combine(settings.OutputDirectory, "logs.db")}");
await logs.EnsureCreatedAsync();
var runner = new ScenarioRunner(settings, logs);

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancellation.Cancel(); };

Console.WriteLine($"Modello {settings.Model}, ragionamento {Option("think", "default")}, {scenarios.Count} scenari x {repetitions} -> {settings.OutputDirectory}");
var runs = new List<ScenarioRun>();
foreach (var scenario in scenarios)
    for (var repetition = 1; repetition <= repetitions && !cancellation.IsCancellationRequested; repetition++)
    {
        Console.Write($"  [{scenario.Number,2}] {scenario.Title} (rip. {repetition})... ");
        var run = await runner.RunAsync(scenario, repetition, cancellation.Token);
        runs.Add(run);
        Console.WriteLine(run.InfrastructureError is not null ? $"NON VALUTABILE: {run.InfrastructureError}"
            : $"{(run.Passed ? "ok" : "FALLITO")} ({run.CheckResults.Count(c => c.Passed)}/{run.CheckResults.Count}, {run.Usage.PromptTokens}+{run.Usage.CompletionTokens} token, {run.Duration.TotalSeconds:0.0} s)");
        // Written after every run: an interrupted session keeps what it measured
        ReportWriter.Write(settings.OutputDirectory, settings, runs);
    }

Console.WriteLine($"Riepilogo: {runs.Count(r => r.Passed)}/{runs.Count} ok. Report: {Path.Combine(settings.OutputDirectory, "report.md")}");
return runs.All(r => r.Passed) ? 0 : 2;

static Dictionary<string, string> ParseArguments(string[] args)
{
    var parsed = new Dictionary<string, string>();
    for (var i = 0; i + 1 < args.Length; i += 2)
        parsed[args[i].TrimStart('-')] = args[i + 1];
    return parsed;
}

static string FindRepositoryRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        if (File.Exists(Path.Combine(dir.FullName, "FieldServiceAgent.slnx"))) return dir.FullName;
    return Directory.GetCurrentDirectory();
}
