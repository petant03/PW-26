using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Agent.Core.Llm;

namespace Agent.Tests;

public class OllamaProviderTests
{
    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public string? RequestBody { get; private set; }
        public Uri? RequestUri { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private static (OllamaProvider Provider, StubHandler Handler) Create(string responseBody, HttpStatusCode status = HttpStatusCode.OK)
    {
        var handler = new StubHandler(status, responseBody);
        return (new OllamaProvider(new HttpClient(handler), new OllamaOptions()), handler);
    }

    private static JsonElement Schema => JsonDocument.Parse("""{"type":"object","properties":{"q":{"type":"string"}}}""").RootElement;

    [Fact]
    public async Task Text_ReturnsContentUsageAndStop()
    {
        var (provider, _) = Create("""{"message":{"role":"assistant","content":"Ciao"},"done_reason":"stop","prompt_eval_count":120,"eval_count":7}""");

        var response = await provider.CompleteAsync(new LlmRequest([ChatMessage.User("hi")], []));

        Assert.Equal("Ciao", response.Message.Content);
        Assert.Equal(LlmFinishReason.Stop, response.FinishReason);
        Assert.Equal(new TokenUsage(120, 7), response.Usage);
        Assert.Null(response.Reasoning);
    }

    [Fact]
    public async Task ToolCalls_AreNormalizedWithMultipleCallsAndGeneratedIds()
    {
        var (provider, _) = Create("""
            {"message":{"role":"assistant","content":"","thinking":"serve la lista","tool_calls":[
              {"function":{"name":"list_technicians","arguments":{"skill":"Idraulica"}}},
              {"id":"abc","function":{"name":"search_customers","arguments":"{\"query\":\"rossi\"}"}}]},
             "done_reason":"stop","prompt_eval_count":5,"eval_count":6}
            """);

        var response = await provider.CompleteAsync(new LlmRequest([ChatMessage.User("x")], []));

        Assert.Equal(LlmFinishReason.ToolCalls, response.FinishReason);
        Assert.Equal("serve la lista", response.Reasoning);
        var calls = response.Message.ToolCalls;
        Assert.Equal(2, calls.Count);
        Assert.Equal("""{"skill":"Idraulica"}""", calls[0].ArgumentsJson);
        Assert.False(string.IsNullOrEmpty(calls[0].Id));
        Assert.Equal("abc", calls[1].Id);
        Assert.Equal("""{"query":"rossi"}""", calls[1].ArgumentsJson);
    }

    [Fact]
    public async Task LengthReason_IsMapped()
    {
        var (provider, _) = Create("""{"message":{"role":"assistant","content":"tagl"},"done_reason":"length"}""");

        var response = await provider.CompleteAsync(new LlmRequest([ChatMessage.User("x")], []));

        Assert.Equal(LlmFinishReason.Length, response.FinishReason);
    }

    [Fact]
    public async Task Request_UsesChatEndpointAndMapsMessagesToolsAndOptions()
    {
        var (provider, handler) = Create("""{"message":{"role":"assistant","content":"ok"}}""");
        var call = new ToolCallRequest("c1", "search_customers", """{"query":"rossi"}""");
        var request = new LlmRequest(
            [ChatMessage.System("sys"), ChatMessage.User("u"), ChatMessage.Assistant("", [call]), ChatMessage.ToolResult(call, "[]")],
            [new ToolDefinition("search_customers", "desc", Schema)])
        { Options = new LlmOptions { Temperature = 0, Think = false, MaxOutputTokens = 256 } };

        await provider.CompleteAsync(request);

        Assert.Equal("http://localhost:11434/api/chat", handler.RequestUri!.ToString());
        var body = JsonNode.Parse(handler.RequestBody!)!;
        Assert.Equal("ornith-1.5:9b", (string?)body["model"]);
        Assert.False((bool)body["stream"]!);
        Assert.False((bool)body["think"]!);
        Assert.Equal(256, (int)body["options"]!["num_predict"]!);
        Assert.Equal(32768, (int)body["options"]!["num_ctx"]!);
        var messages = body["messages"]!.AsArray();
        Assert.Equal(["system", "user", "assistant", "tool"], messages.Select(m => (string)m!["role"]!));
        Assert.Equal("rossi", (string?)messages[2]!["tool_calls"]![0]!["function"]!["arguments"]!["query"]);
        Assert.Equal("search_customers", (string?)messages[3]!["tool_name"]);
        Assert.Equal("function", (string?)body["tools"]![0]!["type"]);
        Assert.Equal("object", (string?)body["tools"]![0]!["function"]!["parameters"]!["type"]);
    }

    [Fact]
    public async Task Request_OmitsThinkAndToolsWhenNotSet()
    {
        var (provider, handler) = Create("""{"message":{"role":"assistant","content":"ok"}}""");

        await provider.CompleteAsync(new LlmRequest([ChatMessage.User("u")], []));

        var body = JsonNode.Parse(handler.RequestBody!)!.AsObject();
        Assert.False(body.ContainsKey("think"));
        Assert.False(body.ContainsKey("tools"));
    }

    [Fact]
    public async Task HttpError_ThrowsWithTheServerDetail()
    {
        var (provider, _) = Create("""{"error":"model not found"}""", HttpStatusCode.NotFound);

        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => provider.CompleteAsync(new LlmRequest([ChatMessage.User("u")], [])));

        Assert.Contains("404", ex.Message);
        Assert.Contains("model not found", ex.Message);
    }
}
