using Agent.Core.Agent;
using Agent.Core.Llm;
using Agent.Core.Logging;
using Agent.Core.Mcp;

namespace Agent.Evals;

/// <summary>Impostazioni di una sessione di valutazione: modello, ragionamento, data simulata, dove sta il server.</summary>
public sealed record EvalSettings(
    string ServerDll, string OllamaUrl, string Model, bool? Think, DateTimeOffset Now, string OutputDirectory, double Temperature = 0, int SeedBase = 0);

/// <summary>Esegue gli scenari uno alla volta contro un server MCP nuovo e un modello vero, raccogliendo esito, token e durata.</summary>
public sealed class ScenarioRunner(EvalSettings settings, AgentLogStore logs)
{
    // Same wording as the interface's role profiles: the evaluation must see what a user would
    private static readonly Dictionary<string, string> RoleDescriptions = new()
    {
        ["Planner"] = "sei il pianificatore: crei e programmi gli interventi di manutenzione e controlli la disponibilità dei tecnici.",
        ["Administration"] = "sei l'amministrazione: segui contratti, rinnovi e pratiche dei clienti."
    };

    public async Task<ScenarioRun> RunAsync(Scenario scenario, int repetition, CancellationToken cancellationToken)
    {
        var run = new ScenarioRun
        {
            Scenario = scenario,
            Repetition = repetition,
            Model = settings.Model,
            Thinking = settings.Think switch { true => "on", false => "off", null => "default" }
        };

        var database = Path.Combine(settings.OutputDirectory, "databases", $"s{scenario.Number:00}-r{repetition}.db");
        Directory.CreateDirectory(Path.GetDirectoryName(database)!);
        File.Delete(database);

        try
        {
            await using var server = await ServerHost.StartAsync(settings.ServerDll, database, settings.Now, cancellationToken);
            await using var mcp = await McpToolClient.ConnectAsync(
                new McpConnectionOptions { Endpoint = server.Endpoint, Role = scenario.Role }, cancellationToken: cancellationToken);
            IMcpToolClient tools = scenario.FailingTool is null ? mcp : new FailingToolClient(mcp, scenario.FailingTool);

            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            var llm = new OllamaProvider(http, new OllamaOptions { BaseUrl = settings.OllamaUrl, Model = settings.Model });
            var loop = new AgentLoop(
                llm, tools, new PolicyConfirmation(scenario.Confirmation),
                new AgentOptions
                {
                    SystemPrompt = SystemPrompt.Build(RoleDescriptions[scenario.Role], settings.Now),
                    Llm = new LlmOptions { Temperature = (float)settings.Temperature, Seed = settings.SeedBase + repetition, Think = settings.Think }
                },
                TimeProvider.System);

            var sessionId = $"s{scenario.Number:00}-r{repetition}";
            var history = new List<ChatMessage>();
            foreach (var turn in scenario.Turns)
            {
                var result = await loop.RunAsync(history, turn, cancellationToken: cancellationToken);
                history.AddRange(result.NewMessages);
                run.Results.Add(result);
                await logs.WriteRunAsync(new AgentRunInfo(sessionId, scenario.Role, llm.ModelName, turn), result, cancellationToken);
            }

            // The model never answered (off, timeout): nothing to judge, and not a failure of the agent
            if (run.Results.Any(r => r.StopReason == StopReason.ModelFailure && r.TotalUsage.PromptTokens == 0))
            {
                run.InfrastructureError = run.Results.First(r => r.StopReason == StopReason.ModelFailure).Error ?? "Il modello non ha risposto.";
                return run;
            }

            foreach (var check in scenario.Checks)
                run.CheckResults.Add((check.Description, check.Passes(run)));
        }
        catch (Exception ex) when (ex is HttpRequestException or TimeoutException or InvalidOperationException or ModelContextProtocol.McpException)
        {
            // Infrastructure trouble (model off, server not starting): the scenario cannot be judged, which is not a failure of the agent
            run.InfrastructureError = ex.Message;
        }
        return run;
    }

    private sealed class PolicyConfirmation(ConfirmationPolicy policy) : IConfirmationHandler
    {
        public Task<ConfirmationDecision> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(policy == ConfirmationPolicy.Approve ? ConfirmationDecision.Approve : ConfirmationDecision.Deny);
    }
}
