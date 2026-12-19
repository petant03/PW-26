using System.Text.Json;
using Agent.Core.Llm;

namespace Agent.Tests;

public class LlmTypesTests
{
    [Fact]
    public void ToolResult_LinksBackToTheRequestedCall()
    {
        var call = new ToolCallRequest("c1", "list_technicians", "{}");

        var message = ChatMessage.ToolResult(call, "[]");

        Assert.Equal(ChatRole.Tool, message.Role);
        Assert.Equal("c1", message.ToolCallId);
        Assert.Equal("list_technicians", message.ToolName);
    }

    [Fact]
    public void Assistant_WithoutToolCalls_HasAnEmptyList()
    {
        Assert.Empty(ChatMessage.Assistant("ciao").ToolCalls);
    }

    [Fact]
    public void TokenUsage_TotalIsTheSum() => Assert.Equal(15, new TokenUsage(10, 5).Total);

    [Fact]
    public async Task Fake_ReturnsScriptedResponsesInOrderAndRecordsRequests()
    {
        var fake = new FakeLlmProvider([
            FakeLlmProvider.Calls(FakeLlmProvider.Call("c1", "a"), FakeLlmProvider.Call("c2", "b")),
            FakeLlmProvider.Text("fatto")]);
        var request = new LlmRequest([ChatMessage.User("ciao")], [new ToolDefinition("a", "d", JsonDocument.Parse("{}").RootElement)]);

        var first = await fake.CompleteAsync(request);
        var second = await fake.CompleteAsync(request);

        Assert.Equal(LlmFinishReason.ToolCalls, first.FinishReason);
        Assert.Equal(2, first.Message.ToolCalls.Count);
        Assert.Equal("fatto", second.Message.Content);
        Assert.Equal(2, fake.Requests.Count);
    }

    [Fact]
    public async Task Fake_WhenScriptIsExhausted_FailsLoudly()
    {
        var fake = new FakeLlmProvider([]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => fake.CompleteAsync(new LlmRequest([], [])));
    }
}
