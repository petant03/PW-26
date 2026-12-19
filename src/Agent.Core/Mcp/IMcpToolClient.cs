namespace Agent.Core.Mcp;

/// <summary>Confine verso il server MCP, separato dal ciclo agentico per poterlo sostituire nei test.</summary>
public interface IMcpToolClient
{
    /// <summary>Tool visibili al ruolo con cui si è connessi.</summary>
    Task<IReadOnlyList<McpToolDescriptor>> ListToolsAsync(CancellationToken cancellationToken = default);

    /// <summary>Esegue un tool. Gli errori del tool, del protocollo e il timeout sono esiti, non eccezioni; i guasti di rete restano eccezioni.</summary>
    Task<ToolCallResult> CallToolAsync(string name, string argumentsJson, CancellationToken cancellationToken = default);
}
