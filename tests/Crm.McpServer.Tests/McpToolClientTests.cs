using System.Text.Json;
using Agent.Core.Mcp;
using Crm.Shared;

namespace Crm.McpServer.Tests;

/// <summary>Il client dell'harness (<c>Agent.Core</c>) contro il vero server in memoria.</summary>
[Collection(McpServerCollection.Name)]
public class McpToolClientTests(McpServerFixture server)
{
    private static readonly Uri Endpoint = new("http://localhost/mcp");

    private Task<McpToolClient> ConnectAsync(UserRole role, TimeSpan? timeout = null, params DelegatingHandler[] handlers) =>
        McpToolClient.ConnectAsync(
            new McpConnectionOptions { Endpoint = Endpoint, Role = role.ToString(), CallTimeout = timeout ?? TimeSpan.FromSeconds(30) },
            server.CreateHttpClient(handlers));

    private sealed class SlowToolCallsHandler : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Content is not null && (await request.Content.ReadAsStringAsync(cancellationToken)).Contains("tools/call"))
                await Task.Delay(Timeout.Infinite, cancellationToken);
            return await base.SendAsync(request, cancellationToken);
        }
    }

    [Fact]
    public async Task ListTools_ReturnsOnlyTheRolesToolsWithReadOnlyFlag()
    {
        await using var planner = await ConnectAsync(UserRole.Planner);

        var tools = await planner.ListToolsAsync();

        Assert.Equal(9, tools.Count);
        Assert.True(tools.Single(t => t.Definition.Name == "list_interventions").IsReadOnly);
        Assert.False(tools.Single(t => t.Definition.Name == "schedule_intervention").IsReadOnly);
        Assert.All(tools, t => Assert.Equal("object", t.Definition.InputSchema.GetProperty("type").GetString()));
        Assert.DoesNotContain(tools, t => t.Definition.Name == "renew_contract");
    }

    [Fact]
    public async Task CallTool_Success_ReturnsTheJsonText()
    {
        await using var planner = await ConnectAsync(UserRole.Planner);

        var result = await planner.CallToolAsync("list_technicians", """{"skill":"Idraulica"}""");

        Assert.Equal(ToolOutcome.Success, result.Outcome);
        using var doc = JsonDocument.Parse(result.Content);
        Assert.True(doc.RootElement.GetArrayLength() > 0);
    }

    [Fact]
    public async Task CallTool_WithNoArguments_Works()
    {
        await using var planner = await ConnectAsync(UserRole.Planner);

        var result = await planner.CallToolAsync("list_technicians", "");

        Assert.Equal(ToolOutcome.Success, result.Outcome);
    }

    [Fact]
    public async Task CallTool_ServerError_IsAToolErrorTheModelCanRead()
    {
        await using var planner = await ConnectAsync(UserRole.Planner);

        var result = await planner.CallToolAsync("get_technician_availability", """{"technician_id":1,"date":"not-a-date"}""");

        Assert.Equal(ToolOutcome.ToolError, result.Outcome);
        using var doc = JsonDocument.Parse(result.Content);
        Assert.Equal("VALIDATION_ERROR", doc.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public async Task CallTool_NotAllowedForTheRole_IsUnavailable()
    {
        await using var administration = await ConnectAsync(UserRole.Administration);

        var result = await administration.CallToolAsync("schedule_intervention", """{"intervention_id":1,"technician_id":1,"start":"2026-10-26T09:00:00Z"}""");

        Assert.Equal(ToolOutcome.Unavailable, result.Outcome);
        using var doc = JsonDocument.Parse(result.Content);
        Assert.Equal("TOOL_UNAVAILABLE", doc.RootElement.GetProperty("error").GetString());
    }

    [Theory]
    [InlineData("{not json")]
    [InlineData("[1,2]")]
    public async Task CallTool_MalformedArguments_AreRejectedWithoutCallingTheServer(string arguments)
    {
        await using var planner = await ConnectAsync(UserRole.Planner);

        var result = await planner.CallToolAsync("list_technicians", arguments);

        Assert.Equal(ToolOutcome.ToolError, result.Outcome);
        Assert.Contains("VALIDATION_ERROR", result.Content);
    }

    [Fact]
    public async Task CallTool_NoAnswerInTime_TimesOut()
    {
        await using var planner = await ConnectAsync(UserRole.Planner, TimeSpan.FromMilliseconds(300), new SlowToolCallsHandler());

        var result = await planner.CallToolAsync("list_technicians", "{}");

        Assert.Equal(ToolOutcome.TimedOut, result.Outcome);
        Assert.Contains("TIMEOUT", result.Content);
    }

    [Fact]
    public async Task CallTool_CallerCancellation_IsNotSwallowed()
    {
        await using var planner = await ConnectAsync(UserRole.Planner, handlers: new SlowToolCallsHandler());
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => planner.CallToolAsync("list_technicians", "{}", cts.Token));
    }
}
