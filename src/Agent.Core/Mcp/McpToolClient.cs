using System.Text.Json;
using Agent.Core.Llm;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Agent.Core.Mcp;

/// <summary>Client MCP su HTTP basato sull'SDK ufficiale; traduce i guasti di una chiamata in esiti che il modello può leggere.</summary>
public sealed class McpToolClient : IMcpToolClient, IAsyncDisposable
{
    private readonly McpClient _client;
    private readonly TimeSpan _callTimeout;

    private McpToolClient(McpClient client, TimeSpan callTimeout)
    {
        _client = client;
        _callTimeout = callTimeout;
    }

    /// <summary>Apre la connessione. <paramref name="httpClient"/> è facoltativo (test); se dato, viene chiuso con il client.</summary>
    public static async Task<McpToolClient> ConnectAsync(McpConnectionOptions options, HttpClient? httpClient = null, CancellationToken cancellationToken = default)
    {
        var transportOptions = new HttpClientTransportOptions
        {
            Endpoint = options.Endpoint,
            AdditionalHeaders = new Dictionary<string, string> { [options.RoleHeaderName] = options.Role }
        };
        var transport = httpClient is null
            ? new HttpClientTransport(transportOptions)
            : new HttpClientTransport(transportOptions, httpClient, ownsHttpClient: true);
        var client = await McpClient.CreateAsync(transport, cancellationToken: cancellationToken);
        return new McpToolClient(client, options.CallTimeout);
    }

    public async Task<IReadOnlyList<McpToolDescriptor>> ListToolsAsync(CancellationToken cancellationToken = default)
    {
        var tools = await _client.ListToolsAsync(cancellationToken: cancellationToken);
        return tools
            .Select(t => new McpToolDescriptor(
                new ToolDefinition(t.Name, t.Description ?? string.Empty, t.JsonSchema),
                IsReadOnly: t.ProtocolTool.Annotations?.ReadOnlyHint == true))
            .ToList();
    }

    public async Task<ToolCallResult> CallToolAsync(string name, string argumentsJson, CancellationToken cancellationToken = default)
    {
        if (!TryParseArguments(argumentsJson, out var arguments, out var problem))
            return Failure(ToolOutcome.ToolError, "VALIDATION_ERROR", problem);

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_callTimeout);
        try
        {
            var result = await _client.CallToolAsync(name, arguments, cancellationToken: timeout.Token);
            var text = string.Join("\n", result.Content.OfType<TextContentBlock>().Select(b => b.Text));
            return new ToolCallResult(result.IsError == true ? ToolOutcome.ToolError : ToolOutcome.Success, text);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return Failure(ToolOutcome.TimedOut, "TIMEOUT", $"The tool '{name}' did not answer within {_callTimeout.TotalSeconds:0} seconds.");
        }
        catch (McpException ex)
        {
            // Unknown tool, or one not allowed for the role: the server answers at protocol level
            return Failure(ToolOutcome.Unavailable, "TOOL_UNAVAILABLE", ex.Message);
        }
    }

    public ValueTask DisposeAsync() => _client.DisposeAsync();

    private static bool TryParseArguments(string argumentsJson, out Dictionary<string, object?>? arguments, out string problem)
    {
        arguments = null;
        problem = string.Empty;
        if (string.IsNullOrWhiteSpace(argumentsJson)) return true;
        try
        {
            using var document = JsonDocument.Parse(argumentsJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                problem = "The tool arguments must be a JSON object.";
                return false;
            }
            arguments = document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value.Clone());
            return true;
        }
        catch (JsonException)
        {
            problem = "The tool arguments are not valid JSON.";
            return false;
        }
    }

    // Same shape as the errors produced by the server's own tools, so the model reads one format
    private static ToolCallResult Failure(ToolOutcome outcome, string code, string message) =>
        new(outcome, JsonSerializer.Serialize(new { error = code, message }));
}
