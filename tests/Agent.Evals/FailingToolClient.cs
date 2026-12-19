using Agent.Core.Mcp;

namespace Agent.Evals;

/// <summary>Avvolge il client MCP e fa fallire un tool, per provare come reagisce l'agente a un guasto del server.</summary>
public sealed class FailingToolClient(IMcpToolClient inner, string failingTool) : IMcpToolClient
{
    public Task<IReadOnlyList<McpToolDescriptor>> ListToolsAsync(CancellationToken cancellationToken = default) => inner.ListToolsAsync(cancellationToken);

    public Task<ToolCallResult> CallToolAsync(string name, string argumentsJson, CancellationToken cancellationToken = default) =>
        name == failingTool
            ? Task.FromResult(new ToolCallResult(ToolOutcome.ToolError, """{"error":"INTERNAL_ERROR","message":"The service failed unexpectedly. Try again later."}"""))
            : inner.CallToolAsync(name, argumentsJson, cancellationToken);
}
