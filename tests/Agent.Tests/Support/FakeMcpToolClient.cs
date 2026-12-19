using System.Text.Json;
using Agent.Core.Llm;
using Agent.Core.Mcp;

namespace Agent.Tests.Support;

/// <summary>Server MCP finto: tool dichiarati dal test, risposte preparate per nome, chiamate registrate.</summary>
public sealed class FakeMcpToolClient : IMcpToolClient
{
    private readonly List<McpToolDescriptor> _tools = [];
    private readonly Dictionary<string, Queue<ToolCallResult>> _results = [];

    public List<(string Name, string ArgumentsJson)> Calls { get; } = [];

    public FakeMcpToolClient WithTool(string name, bool readOnly, params ToolCallResult[] results)
    {
        var schema = JsonDocument.Parse("""{"type":"object"}""").RootElement;
        _tools.Add(new McpToolDescriptor(new ToolDefinition(name, $"{name} description", schema), readOnly));
        _results[name] = new Queue<ToolCallResult>(results);
        return this;
    }

    public Task<IReadOnlyList<McpToolDescriptor>> ListToolsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<McpToolDescriptor>>(_tools);

    public Task<ToolCallResult> CallToolAsync(string name, string argumentsJson, CancellationToken cancellationToken = default)
    {
        Calls.Add((name, argumentsJson));
        var queue = _results[name];
        // The last scripted result repeats, so a loop that keeps calling the same tool needs no long script
        return Task.FromResult(queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public static ToolCallResult Ok(string content = "[]") => new(ToolOutcome.Success, content);
}
