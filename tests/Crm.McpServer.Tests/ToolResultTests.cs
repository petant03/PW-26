using System.Text.Json;
using Crm.Shared;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Crm.McpServer.Tests;

[Collection(McpServerCollection.Name)]
public class ToolResultTests(McpServerFixture server)
{
    private static string Text(CallToolResult result) => ((TextContentBlock)Assert.Single(result.Content)).Text;

    private static Dictionary<string, object?> Args(params (string, object?)[] pairs) => pairs.ToDictionary(p => p.Item1, p => p.Item2);

    [Fact]
    public async Task SearchCustomers_ReturnsCompactJson_WithoutAuditFields_AndTextualEnums()
    {
        await using var client = await server.ConnectAsync(UserRole.Administration);

        var result = await client.CallToolAsync("search_customers", Args(("query", "condominio"), ("max_results", 3)));

        Assert.NotEqual(true, result.IsError);
        var json = Text(result);
        Assert.DoesNotContain("createdUtc", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("updatedUtc", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\n", json);
        using var doc = JsonDocument.Parse(json);
        Assert.Equal(3, doc.RootElement.GetArrayLength());
        Assert.Equal("Condominium", doc.RootElement[0].GetProperty("type").GetString());
        Assert.StartsWith("Condominio", doc.RootElement[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task ListTechnicians_UsesTheSeededDatabase()
    {
        await using var client = await server.ConnectAsync(UserRole.Planner);

        var all = JsonDocument.Parse(Text(await client.CallToolAsync("list_technicians")));
        var plumbing = JsonDocument.Parse(Text(await client.CallToolAsync("list_technicians", Args(("skill", "idraulica")))));
        var withInactive = JsonDocument.Parse(Text(await client.CallToolAsync("list_technicians", Args(("include_inactive", true)))));

        Assert.Equal(7, all.RootElement.GetArrayLength());
        Assert.Equal(4, plumbing.RootElement.GetArrayLength());   // 3 plumbers (one inactive) + 2 with both skills
        Assert.Equal(8, withInactive.RootElement.GetArrayLength());
        Assert.Equal("07:00:00", all.RootElement.EnumerateArray().First(t => t.GetProperty("id").GetInt32() == 3).GetProperty("workStart").GetString());
    }

    [Fact]
    public async Task BusinessError_ComesBackAsStructuredToolError()
    {
        await using var client = await server.ConnectAsync(UserRole.Planner);

        var result = await client.CallToolAsync("list_technicians", Args(("skill", "Gas")));

        Assert.True(result.IsError);
        using var doc = JsonDocument.Parse(Text(result));
        Assert.Equal("VALIDATION_ERROR", doc.RootElement.GetProperty("error").GetString());
        Assert.Contains("Elettrica", doc.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ShortSearchText_IsAStructuredValidationError()
    {
        await using var client = await server.ConnectAsync(UserRole.Planner);

        var result = await client.CallToolAsync("search_customers", Args(("query", "a")));

        Assert.True(result.IsError);
        using var doc = JsonDocument.Parse(Text(result));
        Assert.Equal("VALIDATION_ERROR", doc.RootElement.GetProperty("error").GetString());
    }

    [Theory]
    [InlineData("missing", "Missing required parameter 'query' (a string)")]
    [InlineData("wrong-type", "Parameter 'max_results' must be an integer, but got the string \"many\"")]
    [InlineData("unknown", "Unknown parameter 'name'. Valid parameters: query, max_results")]
    public async Task BadArguments_AreReportedAsStructuredValidationErrors(string kind, string expectedFragment)
    {
        await using var client = await server.ConnectAsync(UserRole.Planner);
        var args = kind switch
        {
            "missing" => Args(),
            "wrong-type" => Args(("query", "rossi"), ("max_results", "many")),
            _ => Args(("name", "rossi"), ("query", "rossi"))
        };

        var result = await client.CallToolAsync("search_customers", args);

        Assert.True(result.IsError);
        using var doc = JsonDocument.Parse(Text(result));
        Assert.Equal("VALIDATION_ERROR", doc.RootElement.GetProperty("error").GetString());
        Assert.Contains(expectedFragment, doc.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task SeveralProblems_AreReportedTogether()
    {
        await using var client = await server.ConnectAsync(UserRole.Planner);

        var result = await client.CallToolAsync("search_customers", Args(("max_results", true), ("extra", 1)));

        using var doc = JsonDocument.Parse(Text(result));
        var message = doc.RootElement.GetProperty("message").GetString()!;
        Assert.Contains("Missing required parameter 'query'", message);
        Assert.Contains("'max_results' must be an integer", message);
        Assert.Contains("Unknown parameter 'extra'", message);
    }

    [Fact]
    public async Task NullForAnOptionalParameter_CountsAsOmitted()
    {
        await using var client = await server.ConnectAsync(UserRole.Planner);

        var result = await client.CallToolAsync("list_technicians", Args(("skill", null)));

        Assert.NotEqual(true, result.IsError);
    }
    [Fact]
    public async Task ToolSchemas_DescribeTheParameters()
    {
        await using var client = await server.ConnectAsync(UserRole.Planner);

        var search = (await client.ListToolsAsync()).Single(t => t.Name == "search_customers");

        Assert.Contains("query", search.JsonSchema.GetProperty("required").EnumerateArray().Select(e => e.GetString()));
        Assert.Contains("Fragment of the customer name", search.JsonSchema.GetProperty("properties").GetProperty("query").GetProperty("description").GetString());
    }
}
