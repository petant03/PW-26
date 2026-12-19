using Agent.Console;
using Agent.Core.Agent;
using Agent.Core.Llm;
using Agent.Core.Logging;
using Agent.Core.Mcp;

// Prova da terminale dell'harness: parla con il server MCP già avviato e con Ollama.
// Uso: dotnet run --project src/Agent.Console -- [--role Planner|Administration] [--mcp url] [--ollama url] [--model nome]
//                                               [--think on|off] [--now 2026-10-23T08:00:00Z] [--logs agent-logs.db]
var arguments = ParseArguments(args);
string Option(string name, string fallback) => arguments.GetValueOrDefault(name, fallback);

var role = Option("role", "Planner");
var now = DateTimeOffset.Parse(Option("now", "2026-10-23T08:00:00Z"));
var roleDescription = role switch
{
    "Planner" => "sei il pianificatore: crei e programmi gli interventi di manutenzione e controlli la disponibilità dei tecnici.",
    "Administration" => "sei l'amministrazione: segui contratti, rinnovi e pratiche dei clienti.",
    _ => throw new ArgumentException($"Unknown role '{role}'. Use Planner or Administration.")
};

var llmOptions = new LlmOptions { Temperature = 0, Think = Option("think", "default") switch { "on" => true, "off" => false, _ => null } };
using var ollamaHttp = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
var ollama = new OllamaProvider(ollamaHttp, new OllamaOptions { BaseUrl = Option("ollama", "http://localhost:11434"), Model = Option("model", "ornith-1.5:9b") });

await using var mcp = await McpToolClient.ConnectAsync(new McpConnectionOptions { Endpoint = new Uri(Option("mcp", "http://localhost:5277/mcp")), Role = role });
var logs = new AgentLogStore($"Data Source={Option("logs", "agent-logs.db")}");
await logs.EnsureCreatedAsync();

var loop = new AgentLoop(ollama, mcp, new ConsoleConfirmation(),
    new AgentOptions { SystemPrompt = SystemPrompt.Build(roleDescription, now), Llm = llmOptions }, TimeProvider.System);

Console.WriteLine($"Ruolo: {role} | modello: {ollama.ModelName} | oggi: {now:yyyy-MM-dd} | tool: {string.Join(", ", (await mcp.ListToolsAsync()).Select(t => t.Definition.Name))}");
Console.WriteLine("Scrivi una richiesta (riga vuota per uscire).");

var sessionId = Guid.NewGuid().ToString("N");
var history = new List<ChatMessage>();
var progress = new ConsoleProgress();
while (true)
{
    Console.Write("\n> ");
    var line = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(line)) break;

    var result = await loop.RunAsync(history, line, progress);
    history.AddRange(result.NewMessages);
    await logs.WriteRunAsync(new AgentRunInfo(sessionId, role, ollama.ModelName, line), result);

    Console.WriteLine();
    Console.WriteLine(result.FinalMessage.Length > 0 ? result.FinalMessage : $"(nessuna risposta: {result.StopReason}{(result.Error is null ? "" : " - " + result.Error)})");
    Console.WriteLine($"  [{result.StopReason}, {result.TotalUsage.PromptTokens}+{result.TotalUsage.CompletionTokens} token, {result.Duration.TotalSeconds:0.0} s]");
}

static Dictionary<string, string> ParseArguments(string[] args)
{
    var parsed = new Dictionary<string, string>();
    for (var i = 0; i + 1 < args.Length; i += 2)
        parsed[args[i].TrimStart('-')] = args[i + 1];
    return parsed;
}

/// <summary>Mostra i passi mentre accadono, in forma compatta.</summary>
internal sealed class ConsoleProgress : IProgress<AgentStep>
{
    public void Report(AgentStep step)
    {
        switch (step)
        {
            case ModelStep m:
                Console.WriteLine($"  . modello: {m.FinishReason}, {m.Usage.PromptTokens}+{m.Usage.CompletionTokens} token, {m.Duration.TotalSeconds:0.0} s");
                break;
            case ToolStep t:
                var shown = t.Result.Length > 120 ? t.Result[..120] + "..." : t.Result;
                Console.WriteLine($"  . tool {t.ToolName} {t.ArgumentsJson} -> {t.Outcome}: {shown}");
                break;
        }
    }
}
