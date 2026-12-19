using System.Text.Json;
using Crm.Shared;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Crm.McpServer.Tests;

/// <summary>I tool di lettura sul database sintetico, con "oggi" fisso al 23 ottobre 2026 (venerdì).</summary>
[Collection(McpServerCollection.Name)]
public class ReadToolsTests(McpServerFixture server)
{
    private static string Text(CallToolResult result) => ((TextContentBlock)Assert.Single(result.Content)).Text;

    private static Dictionary<string, object?> Args(params (string, object?)[] pairs) => pairs.ToDictionary(p => p.Item1, p => p.Item2);

    private async Task<JsonDocument> CallAsync(UserRole role, string tool, params (string, object?)[] pairs)
    {
        await using var client = await server.ConnectAsync(role);
        var result = await client.CallToolAsync(tool, Args(pairs));
        Assert.NotEqual(true, result.IsError);
        return JsonDocument.Parse(Text(result));
    }

    private async Task<(string Error, string Message)> CallExpectingErrorAsync(UserRole role, string tool, params (string, object?)[] pairs)
    {
        await using var client = await server.ConnectAsync(role);
        var result = await client.CallToolAsync(tool, Args(pairs));
        Assert.True(result.IsError);
        using var doc = JsonDocument.Parse(Text(result));
        return (doc.RootElement.GetProperty("error").GetString()!, doc.RootElement.GetProperty("message").GetString()!);
    }

    // ---------- list_interventions ----------

    [Fact]
    public async Task ListInterventions_UrgentUnassignedThisWeek_Scenario1()
    {
        using var doc = await CallAsync(UserRole.Planner, "list_interventions",
            ("unassigned_only", true), ("priority", "urgent"), ("expires_before", "2026-10-30"));

        var items = doc.RootElement.GetProperty("items").EnumerateArray().ToList();
        Assert.True(items.Count >= 5);
        Assert.Equal(items.Count, doc.RootElement.GetProperty("totalCount").GetInt32());
        Assert.All(items, i =>
        {
            Assert.Equal("Requested", i.GetProperty("status").GetString());
            Assert.Equal("Urgent", i.GetProperty("priority").GetString());
            Assert.False(i.TryGetProperty("technicianId", out _));   // null values are omitted
            Assert.True(i.GetProperty("expirationDate").GetDateTimeOffset() < new DateTimeOffset(2026, 10, 30, 0, 0, 0, TimeSpan.Zero));
        });
        var expirations = items.Select(i => i.GetProperty("expirationDate").GetDateTimeOffset()).ToList();
        Assert.Equal(expirations.Order(), expirations);
    }

    [Fact]
    public async Task ListInterventions_AdministrationCanReadToo()
    {
        using var doc = await CallAsync(UserRole.Administration, "list_interventions", ("status", "Planned"), ("max_results", 5));

        Assert.Equal(5, doc.RootElement.GetProperty("items").GetArrayLength());
        Assert.True(doc.RootElement.GetProperty("totalCount").GetInt32() > 5);
    }

    [Fact]
    public async Task ListInterventions_FilterByTechnicianAndWindow()
    {
        using var doc = await CallAsync(UserRole.Planner, "list_interventions",
            ("technician_id", 4), ("scheduled_from", "2026-10-26"), ("scheduled_to", "2026-11-09T00:00:00Z"));

        Assert.All(doc.RootElement.GetProperty("items").EnumerateArray(), i =>
        {
            Assert.Equal(4, i.GetProperty("technicianId").GetInt32());
            var start = i.GetProperty("scheduledStart").GetDateTimeOffset();
            Assert.InRange(start, new DateTimeOffset(2026, 10, 26, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 11, 9, 0, 0, 0, TimeSpan.Zero));
        });
    }

    [Theory]
    [InlineData("status", "Done", "Valid values: Requested, Planned, InProgress, Completed, Cancelled")]
    [InlineData("priority", "Critical", "Valid values: Low, Normal, High, Urgent")]
    [InlineData("expires_before", "next week", "ISO 8601")]
    [InlineData("scheduled_from", "26/10/2026", "ISO 8601")]
    public async Task ListInterventions_BadValues_ExplainWhatIsAccepted(string parameter, string value, string expected)
    {
        var (error, message) = await CallExpectingErrorAsync(UserRole.Planner, "list_interventions", (parameter, value));

        Assert.Equal("VALIDATION_ERROR", error);
        Assert.Contains(expected, message);
    }

    [Fact]
    public async Task ListInterventions_InvertedWindow_IsAServiceValidationError()
    {
        var (error, message) = await CallExpectingErrorAsync(UserRole.Planner, "list_interventions",
            ("scheduled_from", "2026-11-01"), ("scheduled_to", "2026-10-01"));

        Assert.Equal("VALIDATION_ERROR", error);
        Assert.Contains("earlier", message);
    }

    [Fact]
    public async Task ListInterventions_DefaultPayload_StaysWithinATokenBudget()
    {
        await using var client = await server.ConnectAsync(UserRole.Planner);

        var json = Text(await client.CallToolAsync("list_interventions"));

        using var doc = JsonDocument.Parse(json);
        Assert.Equal(20, doc.RootElement.GetProperty("items").GetArrayLength());
        // The harness clips tool results at 10,000 characters: the default list must fit without being cut
        Assert.True(json.Length < 10_000, $"20 interventions take {json.Length} characters");
        Console.WriteLine($"list_interventions (20 items): {json.Length} characters");
    }

    [Fact]
    public async Task Instants_AreCompactUtc()
    {
        using var doc = await CallAsync(UserRole.Planner, "list_interventions", ("status", "Planned"), ("max_results", 1));

        var item = doc.RootElement.GetProperty("items")[0];
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$", item.GetProperty("scheduledStart").GetString());
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$", item.GetProperty("expirationDate").GetString());
    }

    [Fact]
    public async Task MaxResults_AboveTheLimitIsClamped()
    {
        using var doc = await CallAsync(UserRole.Planner, "list_interventions", ("max_results", 500));

        Assert.Equal(50, doc.RootElement.GetProperty("items").GetArrayLength());
    }

    // ---------- get_intervention ----------

    [Fact]
    public async Task GetIntervention_FindsAnyInterventionById_EvenBeyondTheListLimit()
    {
        // 63 is Planned and sorts after the first 50 by expiration date, so list_interventions alone never shows it
        using var doc = await CallAsync(UserRole.Planner, "get_intervention", ("intervention_id", 63));

        Assert.Equal(63, doc.RootElement.GetProperty("id").GetInt32());
        Assert.Equal("Planned", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal(4, doc.RootElement.GetProperty("technicianId").GetInt32());
    }

    [Fact]
    public async Task GetIntervention_UnknownId_IsNotFound()
    {
        var (error, _) = await CallExpectingErrorAsync(UserRole.Administration, "get_intervention", ("intervention_id", 99999));

        Assert.Equal("NOT_FOUND", error);
    }

    // ---------- get_technician_availability ----------

    [Fact]
    public async Task GetTechnicianAvailability_AbsentTechnician_SaysWhy()
    {
        using var doc = await CallAsync(UserRole.Planner, "get_technician_availability", ("technician_id", 1), ("date", "2026-10-26"));

        Assert.Equal("Absence", doc.RootElement.GetProperty("unavailabilityReason").GetString());
        Assert.Equal(0, doc.RootElement.GetProperty("freeSlots").GetArrayLength());
    }

    [Fact]
    public async Task GetTechnicianAvailability_Weekend_AndWorkingDay()
    {
        using var weekend = await CallAsync(UserRole.Planner, "get_technician_availability", ("technician_id", 8), ("date", "2026-10-24"));
        using var friday = await CallAsync(UserRole.Planner, "get_technician_availability",
            ("technician_id", 8), ("date", "2026-10-30"), ("minimum_minutes", 60));

        Assert.Equal("Weekend", weekend.RootElement.GetProperty("unavailabilityReason").GetString());
        Assert.Equal("None", friday.RootElement.GetProperty("unavailabilityReason").GetString());
        Assert.True(friday.RootElement.GetProperty("freeSlots").GetArrayLength() > 0);
    }

    [Fact]
    public async Task GetTechnicianAvailability_BadInput()
    {
        Assert.Equal("VALIDATION_ERROR", (await CallExpectingErrorAsync(UserRole.Planner, "get_technician_availability", ("technician_id", 1), ("date", "domani"))).Error);
        Assert.Equal("NOT_FOUND", (await CallExpectingErrorAsync(UserRole.Planner, "get_technician_availability", ("technician_id", 999), ("date", "2026-10-26"))).Error);
        Assert.Equal("VALIDATION_ERROR", (await CallExpectingErrorAsync(UserRole.Planner, "get_technician_availability", ("technician_id", 1), ("date", "2026-10-26"), ("minimum_minutes", 5))).Error);
    }

    // ---------- list_expiring_plant_checks ----------

    [Fact]
    public async Task ListExpiringPlantChecks_DefaultWindow()
    {
        using var doc = await CallAsync(UserRole.Planner, "list_expiring_plant_checks");

        var items = doc.RootElement.GetProperty("items").EnumerateArray().ToList();
        Assert.True(doc.RootElement.GetProperty("totalCount").GetInt32() >= 10);
        var due = items.Select(i => i.GetProperty("nextCheckDue").GetString()!).ToList();
        Assert.Equal(due.Order(StringComparer.Ordinal), due);
        Assert.All(items, i => Assert.True(i.GetProperty("daysToDue").GetInt32() <= 30));
    }

    [Fact]
    public async Task ListExpiringPlantChecks_InvalidWindow_IsValidationError() =>
        Assert.Equal("VALIDATION_ERROR", (await CallExpectingErrorAsync(UserRole.Planner, "list_expiring_plant_checks", ("within_days", 400))).Error);

    // ---------- contracts ----------

    [Fact]
    public async Task ListContracts_ExpiringWithin30Days_Scenario6()
    {
        using var doc = await CallAsync(UserRole.Administration, "list_contracts", ("expiring_within_days", 30));

        var items = doc.RootElement.GetProperty("items").EnumerateArray().ToList();
        Assert.True(items.Count >= 4);
        Assert.All(items, c =>
        {
            Assert.Equal("Active", c.GetProperty("status").GetString());
            Assert.InRange(c.GetProperty("daysToExpiry").GetInt32(), 0, 30);
        });
    }

    [Fact]
    public async Task ListContracts_Expired_AndDetails()
    {
        using var expired = await CallAsync(UserRole.Administration, "list_contracts", ("status", "expired"));
        var first = expired.RootElement.GetProperty("items")[0];
        Assert.True(first.GetProperty("daysToExpiry").GetInt32() < 0);

        using var details = await CallAsync(UserRole.Administration, "get_contract_details", ("contract_id", first.GetProperty("id").GetInt32()));

        Assert.Equal(first.GetProperty("customer").GetString(), details.RootElement.GetProperty("customer").GetString());
        Assert.True(details.RootElement.GetProperty("plants").GetArrayLength() >= 1);
        Assert.True(details.RootElement.TryGetProperty("openInterventionCount", out _));
    }

    [Fact]
    public async Task ContractTools_BadInput()
    {
        Assert.Equal("NOT_FOUND", (await CallExpectingErrorAsync(UserRole.Administration, "get_contract_details", ("contract_id", 999))).Error);
        Assert.Equal("VALIDATION_ERROR", (await CallExpectingErrorAsync(UserRole.Administration, "list_contracts", ("status", "Old"))).Error);
        Assert.Equal("VALIDATION_ERROR", (await CallExpectingErrorAsync(UserRole.Administration, "list_contracts", ("status", "Expired"), ("expiring_within_days", 30))).Error);
    }

    // ---------- list_practices ----------

    [Fact]
    public async Task ListPractices_DefaultsToOpenWork_AndFlagsOverdue()
    {
        using var doc = await CallAsync(UserRole.Administration, "list_practices", ("expiring_within_days", 7));

        var items = doc.RootElement.GetProperty("items").EnumerateArray().ToList();
        Assert.NotEmpty(items);
        Assert.All(items, p =>
        {
            Assert.NotEqual("Closed", p.GetProperty("status").GetString());
            Assert.True(p.GetProperty("daysToExpiry").GetInt32() <= 7);
        });
    }

    [Fact]
    public async Task ListPractices_FilterByTypeAndBadValues()
    {
        using var renewals = await CallAsync(UserRole.Administration, "list_practices", ("type", "renewal"), ("include_closed", true));
        Assert.All(renewals.RootElement.GetProperty("items").EnumerateArray(), p => Assert.Equal("Renewal", p.GetProperty("type").GetString()));

        var (error, message) = await CallExpectingErrorAsync(UserRole.Administration, "list_practices", ("type", "Invoice"));
        Assert.Equal("VALIDATION_ERROR", error);
        Assert.Contains("Quote, Renewal, Complaint, Dispute", message);
    }

    // ---------- all read tools ----------

    [Fact]
    public async Task NoReadTool_EverLeaksAuditFields()
    {
        var calls = new (UserRole Role, string Tool)[]
        {
            (UserRole.Planner, "search_customers"), (UserRole.Planner, "list_technicians"), (UserRole.Planner, "list_interventions"),
            (UserRole.Planner, "get_intervention"), (UserRole.Planner, "list_expiring_plant_checks"), (UserRole.Administration, "list_contracts"), (UserRole.Administration, "list_practices")
        };
        foreach (var (role, tool) in calls)
        {
            await using var client = await server.ConnectAsync(role);
            var args = tool switch
            {
                "search_customers" => Args(("query", "co")),
                "get_intervention" => Args(("intervention_id", 63)),
                _ => []
            };
            var json = Text(await client.CallToolAsync(tool, args));
            Assert.DoesNotContain("createdUtc", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("updatedUtc", json, StringComparison.OrdinalIgnoreCase);
        }
    }
}
