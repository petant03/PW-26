using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Agent.Core.Llm;

/// <summary>Adattatore verso Ollama locale (<c>/api/chat</c>, senza streaming): traduce i tipi normalizzati nel formato di Ollama e viceversa.</summary>
public sealed class OllamaProvider(HttpClient http, OllamaOptions options) : ILlmProvider
{
    public string ModelName => options.Model;

    public async Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        using var response = await http.PostAsJsonAsync(new Uri(new Uri(options.BaseUrl), "/api/chat"), BuildBody(request), cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"Ollama returned {(int)response.StatusCode}: {detail}");
        }

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        return ParseResponse(document.RootElement, stopwatch.Elapsed);
    }

    private JsonObject BuildBody(LlmRequest request)
    {
        var modelOptions = new JsonObject { ["temperature"] = request.Options.Temperature, ["num_ctx"] = options.ContextTokens };
        if (request.Options.MaxOutputTokens is { } max) modelOptions["num_predict"] = max;
        if (request.Options.Seed is { } seed) modelOptions["seed"] = seed;

        var body = new JsonObject
        {
            ["model"] = options.Model,
            ["stream"] = false,
            ["messages"] = new JsonArray(request.Messages.Select(ToOllamaMessage).ToArray()),
            ["options"] = modelOptions
        };
        if (request.Options.Think is { } think) body["think"] = think;
        if (request.Tools.Count > 0)
            body["tools"] = new JsonArray(request.Tools.Select(t => (JsonNode)new JsonObject
            {
                ["type"] = "function",
                ["function"] = new JsonObject
                {
                    ["name"] = t.Name,
                    ["description"] = t.Description,
                    ["parameters"] = JsonNode.Parse(t.InputSchema.GetRawText())
                }
            }).ToArray());
        return body;
    }

    private static JsonNode ToOllamaMessage(ChatMessage message)
    {
        var json = new JsonObject
        {
            ["role"] = message.Role.ToString().ToLowerInvariant(),
            ["content"] = message.Content
        };
        if (message.Role == ChatRole.Tool && message.ToolName is not null) json["tool_name"] = message.ToolName;
        if (message.ToolCalls.Count > 0)
            json["tool_calls"] = new JsonArray(message.ToolCalls.Select(c => (JsonNode)new JsonObject
            {
                ["function"] = new JsonObject { ["name"] = c.Name, ["arguments"] = JsonNode.Parse(c.ArgumentsJson) }
            }).ToArray());
        return json;
    }

    private static LlmResponse ParseResponse(JsonElement root, TimeSpan duration)
    {
        var message = root.GetProperty("message");
        var content = message.TryGetProperty("content", out var c) ? c.GetString() ?? string.Empty : string.Empty;
        var reasoning = message.TryGetProperty("thinking", out var t) ? t.GetString() : null;

        var calls = new List<ToolCallRequest>();
        if (message.TryGetProperty("tool_calls", out var toolCalls))
            foreach (var call in toolCalls.EnumerateArray())
            {
                var function = call.GetProperty("function");
                // Ollama sends the arguments as an object; some models send them as a string
                var arguments = function.TryGetProperty("arguments", out var a) ? a : default;
                var argumentsJson = arguments.ValueKind switch
                {
                    JsonValueKind.Object => arguments.GetRawText(),
                    JsonValueKind.String => arguments.GetString()!,
                    _ => "{}"
                };
                var id = call.TryGetProperty("id", out var i) && i.GetString() is { Length: > 0 } given ? given : $"call_{Guid.NewGuid():N}"[..13];
                calls.Add(new ToolCallRequest(id, function.GetProperty("name").GetString()!, argumentsJson));
            }

        var doneReason = root.TryGetProperty("done_reason", out var d) ? d.GetString() : null;
        return new LlmResponse
        {
            Message = ChatMessage.Assistant(content, calls),
            Reasoning = string.IsNullOrEmpty(reasoning) ? null : reasoning,
            FinishReason = calls.Count > 0 ? LlmFinishReason.ToolCalls : doneReason == "length" ? LlmFinishReason.Length : LlmFinishReason.Stop,
            Usage = new TokenUsage(Count(root, "prompt_eval_count"), Count(root, "eval_count")),
            Duration = duration
        };
    }

    private static int Count(JsonElement root, string name) => root.TryGetProperty(name, out var v) && v.TryGetInt32(out var n) ? n : 0;
}
