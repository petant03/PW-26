using Agent.Core.Mcp;
using Crm.Shared;
using Microsoft.Extensions.Options;
using Web.App.Settings;

namespace Web.App.Services;

/// <summary>Interroga il server MCP per sapere quali tool vede un ruolo (e quindi se il server è raggiungibile).</summary>
public sealed class ToolCatalog(IOptions<AgentSettings> settings)
{
    /// <summary>Tool del ruolo, o <c>null</c> con il motivo dell'errore se il server non risponde.</summary>
    public async Task<(IReadOnlyList<McpToolDescriptor>? Tools, string? Error)> ListAsync(UserRole role, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var client = await McpToolClient.ConnectAsync(
                new McpConnectionOptions { Endpoint = new Uri(settings.Value.McpEndpoint), Role = role.ToString(), CallTimeout = TimeSpan.FromSeconds(10) },
                cancellationToken: cancellationToken);
            return (await client.ListToolsAsync(cancellationToken), null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or ModelContextProtocol.McpException)
        {
            return (null, ex.Message);
        }
    }
}
