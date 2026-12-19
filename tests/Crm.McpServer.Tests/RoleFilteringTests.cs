using System.Net;
using System.Text.Json;
using Crm.Shared;
using ModelContextProtocol;

namespace Crm.McpServer.Tests;

[Collection(McpServerCollection.Name)]
public class RoleFilteringTests(McpServerFixture server)
{
    // The role matrix (Planner 9 tools, Administration 8)
    private static readonly string[] PlannerTools = ["create_intervention", "get_intervention", "get_technician_availability", "list_expiring_plant_checks", "list_interventions", "list_technicians", "reschedule_intervention", "schedule_intervention", "search_customers"];
    private static readonly string[] AdministrationTools = ["create_practice", "get_contract_details", "get_intervention", "list_contracts", "list_interventions", "list_practices", "renew_contract", "search_customers"];

    [Fact]
    public async Task Health_IsPublic()
    {
        var response = await server.Http.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Administrator")]
    [InlineData("1")]
    public async Task McpEndpoint_RejectsMissingOrInvalidRole(string? role)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/mcp") { Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json") };
        if (role is not null) request.Headers.TryAddWithoutValidation("X-Role", role);

        var response = await server.Http.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("INVALID_ROLE", body.RootElement.GetProperty("error").GetString());
        Assert.Contains("Planner", body.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Planner_SeesItsTools()
    {
        await using var client = await server.ConnectAsync(UserRole.Planner);

        var names = (await client.ListToolsAsync()).Select(t => t.Name).Order(StringComparer.Ordinal).ToList();

        Assert.Equal(PlannerTools, names);
    }

    [Fact]
    public async Task Administration_DoesNotSeePlannerTools()
    {
        await using var client = await server.ConnectAsync(UserRole.Administration);

        var names = (await client.ListToolsAsync()).Select(t => t.Name).Order(StringComparer.Ordinal).ToList();

        Assert.Equal(AdministrationTools, names);
    }

    [Fact]
    public async Task RoleHeader_IsCaseInsensitive()
    {
        await using var client = await server.ConnectAsync("planner");

        Assert.Contains(await client.ListToolsAsync(), t => t.Name == "list_technicians");
    }

    [Fact]
    public async Task Administration_CallingAPlannerTool_IsRejectedAsUnknown()
    {
        await using var client = await server.ConnectAsync(UserRole.Administration);

        var ex = await Assert.ThrowsAsync<McpProtocolException>(() => client.CallToolAsync("list_technicians").AsTask());

        Assert.Contains("Unknown tool", ex.Message);
    }

    [Fact]
    public async Task EveryRegisteredTool_DeclaresItsRoles()
    {
        var toolTypes = typeof(Program).Assembly.GetTypes()
            .Where(t => t.GetCustomAttributes(typeof(ModelContextProtocol.Server.McpServerToolTypeAttribute), false).Length > 0);
        var methods = toolTypes.SelectMany(t => t.GetMethods())
            .Where(m => m.GetCustomAttributes(typeof(ModelContextProtocol.Server.McpServerToolAttribute), false).Length > 0)
            .ToList();

        Assert.NotEmpty(methods);
        Assert.All(methods, m => Assert.True(
            m.GetCustomAttributes(typeof(Roles.AllowedRolesAttribute), false).Length == 1,
            $"{m.DeclaringType!.Name}.{m.Name} has no [AllowedRoles]: it would be hidden from everyone."));
    }
}
