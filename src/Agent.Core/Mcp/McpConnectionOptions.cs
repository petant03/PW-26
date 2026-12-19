namespace Agent.Core.Mcp;

/// <summary>Dove e come connettersi al server MCP.</summary>
public sealed class McpConnectionOptions
{
    public required Uri Endpoint { get; init; }

    /// <summary>Ruolo simulato, inviato a ogni richiesta nell'intestazione <see cref="RoleHeaderName"/>.</summary>
    public required string Role { get; init; }

    public string RoleHeaderName { get; init; } = "X-Role";

    /// <summary>Tempo massimo di una singola chiamata a un tool.</summary>
    public TimeSpan CallTimeout { get; init; } = TimeSpan.FromSeconds(30);
}
