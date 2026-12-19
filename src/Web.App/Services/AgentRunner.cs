using Agent.Core.Agent;
using Agent.Core.Llm;
using Agent.Core.Logging;
using Agent.Core.Mcp;
using Microsoft.Extensions.Options;
using Web.App.Roles;
using Web.App.Settings;

namespace Web.App.Services;

/// <summary>Mette insieme modello, client MCP del ruolo e ciclo agentico per una richiesta, poi ne registra il log.</summary>
public sealed class AgentRunner(
    IOptions<AgentSettings> options,
    IHttpClientFactory httpClients,
    AgentLogStore logs,
    TimeProvider time,
    ILogger<AgentRunner> logger) : IAgentRunner
{
    public const string OllamaClientName = "ollama";

    public async Task<AgentRunResult> RunAsync(
        AgentRunRequest request, IConfirmationHandler confirmation, IProgress<AgentStep> progress, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var profile = RoleProfile.For(request.Role);

        var ollama = new OllamaProvider(
            httpClients.CreateClient(OllamaClientName), new OllamaOptions { BaseUrl = settings.OllamaBaseUrl, Model = settings.Model });
        // The server keeps no session: one short connection per request, with the role in the header
        await using var mcp = await McpToolClient.ConnectAsync(
            new McpConnectionOptions { Endpoint = new Uri(settings.McpEndpoint), Role = request.Role.ToString() },
            cancellationToken: cancellationToken);

        var loop = new AgentLoop(
            ollama, mcp, confirmation,
            new AgentOptions
            {
                SystemPrompt = SystemPrompt.Build(profile.PromptDescription, settings.SimulatedNow),
                Llm = new LlmOptions { Temperature = 0, Think = settings.Think }
            },
            time);

        var result = await loop.RunAsync(request.History, request.UserMessage, progress, cancellationToken);
        await WriteLogAsync(new AgentRunInfo(request.SessionId, request.Role.ToString(), ollama.ModelName, request.UserMessage), result);
        return result;
    }

    private async Task WriteLogAsync(AgentRunInfo info, AgentRunResult result)
    {
        try
        {
            await logs.WriteRunAsync(info, result);
        }
        catch (Exception ex)
        {
            // A broken log file must not take the conversation down with it
            logger.LogWarning(ex, "Could not write the agent log for run {RunId}.", info.RunId);
        }
    }
}
