using System.Text.Json;
using Crm.Shared;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Crm.McpServer.Tests;

/// <summary>I tool di scrittura, su un database proprio (le modifiche non toccano gli altri test). "Oggi" è venerdì 23 ottobre 2026.</summary>
[Collection(McpServerWritesCollection.Name)]
public class WriteToolsTests(McpServerFixture server)
{
    private static readonly string[] WriteToolNames =
        ["create_intervention", "schedule_intervention", "reschedule_intervention", "create_practice", "renew_contract"];

    private static Dictionary<string, object?> Args(params (string, object?)[] pairs) => pairs.ToDictionary(p => p.Item1, p => p.Item2);

    private sealed record Reply(bool IsError, JsonElement Json, JsonDocument Owner) : IDisposable
    {
        public string? Error => IsError ? Json.GetProperty("error").GetString() : null;
        public string? Message => IsError ? Json.GetProperty("message").GetString() : null;
        public void Dispose() => Owner.Dispose();
    }

    private async Task<Reply> CallAsync(UserRole role, string tool, params (string, object?)[] pairs)
    {
        await using var client = await server.ConnectAsync(role);
        var result = await client.CallToolAsync(tool, Args(pairs));
        var doc = JsonDocument.Parse(((TextContentBlock)Assert.Single(result.Content)).Text);
        return new Reply(result.IsError == true, doc.RootElement, doc);
    }

    private async Task<Reply> OkAsync(UserRole role, string tool, params (string, object?)[] pairs)
    {
        var reply = await CallAsync(role, tool, pairs);
        Assert.False(reply.IsError, reply.Message);
        return reply;
    }

    /// <summary>Un impianto elettrico senza contratto, per creare interventi senza incontrare la regola 5.</summary>
    private async Task<int> FreeElectricalPlantAsync()
    {
        using var checks = await OkAsync(UserRole.Planner, "list_expiring_plant_checks", ("within_days", 365), ("max_results", 100));
        return checks.Json.GetProperty("items").EnumerateArray()
            .First(i => i.GetProperty("type").GetString() == "Electrical" && !i.TryGetProperty("contractId", out _))
            .GetProperty("plantId").GetInt32();
    }

    private async Task<int> CreateInterventionAsync(int plantId, string description, string expiration = "2026-11-10T17:00:00Z", int minutes = 60)
    {
        using var created = await OkAsync(UserRole.Planner, "create_intervention",
            ("plant_id", plantId), ("type", "Inspection"), ("expiration_date", expiration), ("description", description),
            ("estimated_minutes", minutes), ("priority", "High"));
        return created.Json.GetProperty("id").GetInt32();
    }

    /// <summary>Un tecnico con la competenza e una fascia libera di almeno <paramref name="minutes"/> in quel giorno.</summary>
    private async Task<(int TechnicianId, string Start)> FreeSlotAsync(string skill, string date, int minutes = 60)
    {
        using var technicians = await OkAsync(UserRole.Planner, "list_technicians", ("skill", skill));
        foreach (var technician in technicians.Json.EnumerateArray())
        {
            var id = technician.GetProperty("id").GetInt32();
            using var availability = await OkAsync(UserRole.Planner, "get_technician_availability",
                ("technician_id", id), ("date", date), ("minimum_minutes", minutes));
            var slots = availability.Json.GetProperty("freeSlots");
            if (slots.GetArrayLength() > 0) return (id, slots[0].GetProperty("start").GetString()!);
        }
        throw new InvalidOperationException($"No {skill} technician has a free slot on {date}.");
    }

    // ---------- Planner: create, schedule, reschedule ----------

    [Fact]
    public async Task Planner_CreatesSchedulesAndReschedules()
    {
        var plantId = await FreeElectricalPlantAsync();
        var id = await CreateInterventionAsync(plantId, "Verifica quadro (flusso completo)");

        var (technicianId, start) = await FreeSlotAsync("Elettrica", "2026-11-03");
        using var scheduled = await OkAsync(UserRole.Planner, "schedule_intervention",
            ("intervention_id", id), ("technician_id", technicianId), ("start", start));
        Assert.Equal("Planned", scheduled.Json.GetProperty("status").GetString());
        Assert.Equal(technicianId, scheduled.Json.GetProperty("technicianId").GetInt32());
        Assert.Equal(DateTimeOffset.Parse(start), scheduled.Json.GetProperty("scheduledStart").GetDateTimeOffset());

        var (_, nextStart) = await FreeSlotAsync("Elettrica", "2026-11-04");
        using var moved = await OkAsync(UserRole.Planner, "reschedule_intervention", ("intervention_id", id), ("new_start", nextStart));
        Assert.Equal(DateTimeOffset.Parse(nextStart), moved.Json.GetProperty("scheduledStart").GetDateTimeOffset());

        using var listed = await OkAsync(UserRole.Planner, "list_interventions", ("technician_id", technicianId), ("status", "Planned"));
        Assert.Contains(listed.Json.GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetInt32() == id);
    }

    [Fact]
    public async Task CreateIntervention_ReturnsTheRequestedIntervention_AndRejectsDuplicates()
    {
        var plantId = await FreeElectricalPlantAsync();

        using var first = await OkAsync(UserRole.Planner, "create_intervention",
            ("plant_id", plantId), ("type", "fault"), ("expiration_date", "2026-11-10"), ("description", "Guasto duplicato"));
        var duplicate = await CallAsync(UserRole.Planner, "create_intervention",
            ("plant_id", plantId), ("type", "Fault"), ("expiration_date", "2026-11-12"), ("description", "Guasto duplicato"));

        Assert.Equal("Requested", first.Json.GetProperty("status").GetString());
        Assert.Equal("Normal", first.Json.GetProperty("priority").GetString());          // default priority
        Assert.Equal(60, first.Json.GetProperty("estimatedMinutes").GetInt32());          // default duration
        Assert.Equal("Elettrica", first.Json.GetProperty("requiredSkill").GetString());
        Assert.Equal("VALIDATION_ERROR", duplicate.Error);
        Assert.Contains($"id {first.Json.GetProperty("id").GetInt32()}", duplicate.Message);
    }

    [Fact]
    public async Task CreateIntervention_BadInput()
    {
        var plantId = await FreeElectricalPlantAsync();

        var missingType = await CallAsync(UserRole.Planner, "create_intervention",
            ("plant_id", plantId), ("type", ""), ("expiration_date", "2026-11-10"), ("description", "x"));
        var badType = await CallAsync(UserRole.Planner, "create_intervention",
            ("plant_id", plantId), ("type", "Maintenance"), ("expiration_date", "2026-11-10"), ("description", "x"));
        var badDate = await CallAsync(UserRole.Planner, "create_intervention",
            ("plant_id", plantId), ("type", "Fault"), ("expiration_date", "entro venerdì"), ("description", "x"));
        var pastDate = await CallAsync(UserRole.Planner, "create_intervention",
            ("plant_id", plantId), ("type", "Fault"), ("expiration_date", "2026-10-01"), ("description", "x"));
        var noPlant = await CallAsync(UserRole.Planner, "create_intervention",
            ("plant_id", 99999), ("type", "Fault"), ("expiration_date", "2026-11-10"), ("description", "x"));

        Assert.Equal("VALIDATION_ERROR", missingType.Error);
        Assert.Contains("Scheduled, Fault, Inspection", badType.Message);
        Assert.Equal("VALIDATION_ERROR", badDate.Error);
        Assert.Equal("VALIDATION_ERROR", pastDate.Error);
        Assert.Equal("NOT_FOUND", noPlant.Error);
    }

    [Fact]
    public async Task ScheduleIntervention_BusinessRulesComeBackAsStructuredErrors()
    {
        var plantId = await FreeElectricalPlantAsync();
        var id = await CreateInterventionAsync(plantId, "Regole di programmazione");

        // rule 2: a plumber cannot do an electrical job
        using var plumbers = await OkAsync(UserRole.Planner, "list_technicians", ("skill", "Idraulica"));
        var plumber = plumbers.Json.EnumerateArray().First(t => t.GetProperty("skills").GetArrayLength() == 1).GetProperty("id").GetInt32();
        var wrongSkill = await CallAsync(UserRole.Planner, "schedule_intervention",
            ("intervention_id", id), ("technician_id", plumber), ("start", "2026-11-03T09:00:00Z"));
        Assert.Equal("SKILL_MISMATCH", wrongSkill.Error);
        Assert.Contains("Active technicians with this skill", wrongSkill.Message);

        var (electrician, _) = await FreeSlotAsync("Elettrica", "2026-11-03");

        // rule 3: a bare date means midnight UTC, outside working hours
        var offHours = await CallAsync(UserRole.Planner, "schedule_intervention",
            ("intervention_id", id), ("technician_id", electrician), ("start", "2026-11-03"));
        Assert.Equal("TECHNICIAN_UNAVAILABLE", offHours.Error);
        Assert.Contains("working hours", offHours.Message);

        // start in the past
        var past = await CallAsync(UserRole.Planner, "schedule_intervention",
            ("intervention_id", id), ("technician_id", electrician), ("start", "2026-10-01T09:00:00Z"));
        Assert.Equal("VALIDATION_ERROR", past.Error);

        // rule 4: would end after the expiration date
        var tight = await CreateInterventionAsync(plantId, "Scadenza stretta", expiration: "2026-11-03T12:00:00Z");
        var late = await CallAsync(UserRole.Planner, "schedule_intervention",
            ("intervention_id", tight), ("technician_id", electrician), ("start", "2026-11-03T11:30:00Z"));
        Assert.Equal("EXPIRATION_DATE_EXCEEDED", late.Error);

        var unknown = await CallAsync(UserRole.Planner, "schedule_intervention",
            ("intervention_id", 99999), ("technician_id", electrician), ("start", "2026-11-03T09:00:00Z"));
        Assert.Equal("NOT_FOUND", unknown.Error);
    }

    [Fact]
    public async Task RescheduleIntervention_Rule6_AndStatusChecks()
    {
        using var completed = await OkAsync(UserRole.Planner, "list_interventions", ("status", "Completed"), ("max_results", 1));
        var completedId = completed.Json.GetProperty("items")[0].GetProperty("id").GetInt32();
        var requestedId = await CreateInterventionAsync(await FreeElectricalPlantAsync(), "Ancora da programmare");

        var finished = await CallAsync(UserRole.Planner, "reschedule_intervention", ("intervention_id", completedId), ("new_start", "2026-11-05T09:00:00Z"));
        var notScheduled = await CallAsync(UserRole.Planner, "reschedule_intervention", ("intervention_id", requestedId), ("new_start", "2026-11-05T09:00:00Z"));
        var scheduleCompleted = await CallAsync(UserRole.Planner, "schedule_intervention",
            ("intervention_id", completedId), ("technician_id", 1), ("start", "2026-11-05T09:00:00Z"));

        Assert.Equal("INVALID_STATUS_TRANSITION", finished.Error);
        Assert.Contains("can no longer be moved", finished.Message);
        Assert.Equal("INVALID_STATUS_TRANSITION", notScheduled.Error);
        Assert.Contains("schedule_intervention", notScheduled.Message);
        Assert.Equal("INVALID_STATUS_TRANSITION", scheduleCompleted.Error);
    }

    [Fact]
    public async Task ScheduleIntervention_RefusesTwoJobsAtTheSameTime()
    {
        var plantId = await FreeElectricalPlantAsync();
        var first = await CreateInterventionAsync(plantId, "Primo lavoro");
        var second = await CreateInterventionAsync(plantId, "Secondo lavoro");
        var (technician, start) = await FreeSlotAsync("Elettrica", "2026-11-05");

        using var ok = await OkAsync(UserRole.Planner, "schedule_intervention", ("intervention_id", first), ("technician_id", technician), ("start", start));
        var clash = await CallAsync(UserRole.Planner, "schedule_intervention", ("intervention_id", second), ("technician_id", technician), ("start", start));

        Assert.Equal("TECHNICIAN_UNAVAILABLE", clash.Error);
        Assert.Contains($"already has intervention {first}", clash.Message);
    }

    // ---------- Administration: practices and contracts ----------

    [Fact]
    public async Task Administration_CreatesPractices_AndRejectsDuplicates()
    {
        using var customers = await OkAsync(UserRole.Administration, "search_customers", ("query", "condominio"), ("max_results", 1));
        var customerId = customers.Json[0].GetProperty("id").GetInt32();

        using var created = await OkAsync(UserRole.Administration, "create_practice",
            ("customer_id", customerId), ("type", "quote"), ("description", "Preventivo sostituzione caldaia"));
        var duplicate = await CallAsync(UserRole.Administration, "create_practice",
            ("customer_id", customerId), ("type", "Quote"), ("description", "Preventivo sostituzione caldaia"));
        using var withDeadline = await OkAsync(UserRole.Administration, "create_practice",
            ("customer_id", customerId), ("type", "Complaint"), ("description", "Reclamo test"), ("expiration_date", "2026-11-15"));

        Assert.Equal("Open", created.Json.GetProperty("status").GetString());
        Assert.Equal(30, created.Json.GetProperty("daysToExpiry").GetInt32());
        Assert.Equal("VALIDATION_ERROR", duplicate.Error);
        Assert.Equal(23, withDeadline.Json.GetProperty("daysToExpiry").GetInt32());
    }

    [Fact]
    public async Task CreatePractice_BadInput()
    {
        var noCustomer = await CallAsync(UserRole.Administration, "create_practice", ("customer_id", 99999), ("type", "Quote"), ("description", "x"));
        var badType = await CallAsync(UserRole.Administration, "create_practice", ("customer_id", 1), ("type", "Invoice"), ("description", "x"));
        var past = await CallAsync(UserRole.Administration, "create_practice", ("customer_id", 1), ("type", "Quote"), ("description", "x"), ("expiration_date", "2026-10-01"));

        Assert.Equal("NOT_FOUND", noCustomer.Error);
        Assert.Contains("Quote, Renewal, Complaint, Dispute", badType.Message);
        Assert.Equal("VALIDATION_ERROR", past.Error);
    }

    [Fact]
    public async Task CrossRole_ExpiredContractBlocksThePlanner_UntilAdministrationRenews_Scenario7()
    {
        using var expired = await OkAsync(UserRole.Administration, "list_contracts", ("status", "Expired"));
        var contractId = expired.Json.GetProperty("items")[0].GetProperty("id").GetInt32();
        using var details = await OkAsync(UserRole.Administration, "get_contract_details", ("contract_id", contractId));
        var plantId = details.Json.GetProperty("plants")[0].GetProperty("id").GetInt32();

        var blocked = await CallAsync(UserRole.Planner, "create_intervention",
            ("plant_id", plantId), ("type", "Fault"), ("expiration_date", "2026-11-10"), ("description", "Guasto su contratto scaduto"));
        using var renewed = await OkAsync(UserRole.Administration, "renew_contract", ("contract_id", contractId), ("months", 12));
        using var allowed = await OkAsync(UserRole.Planner, "create_intervention",
            ("plant_id", plantId), ("type", "Fault"), ("expiration_date", "2026-11-10"), ("description", "Guasto su contratto scaduto"));

        Assert.Equal("CONTRACT_EXPIRED", blocked.Error);
        Assert.Contains("Administration must renew", blocked.Message);
        Assert.Equal("Active", renewed.Json.GetProperty("status").GetString());
        Assert.Equal(365, renewed.Json.GetProperty("daysToExpiry").GetInt32());   // restarts from today (23 Oct 2026) for 12 months
        Assert.Equal("Requested", allowed.Json.GetProperty("status").GetString());
    }

    [Fact]
    public async Task RenewContract_BadInput()
    {
        using var cancelled = await OkAsync(UserRole.Administration, "list_contracts", ("status", "Cancelled"));
        var cancelledId = cancelled.Json.GetProperty("items")[0].GetProperty("id").GetInt32();

        Assert.Equal("INVALID_STATUS_TRANSITION", (await CallAsync(UserRole.Administration, "renew_contract", ("contract_id", cancelledId))).Error);
        Assert.Equal("NOT_FOUND", (await CallAsync(UserRole.Administration, "renew_contract", ("contract_id", 99999))).Error);
        Assert.Equal("VALIDATION_ERROR", (await CallAsync(UserRole.Administration, "renew_contract", ("contract_id", cancelledId), ("months", 0))).Error);
        Assert.Equal("VALIDATION_ERROR", (await CallAsync(UserRole.Administration, "renew_contract", ("contract_id", cancelledId), ("annual_fee", -5))).Error);
    }

    [Fact]
    public async Task RenewContract_RepeatedRenewals_HitTheHorizon()
    {
        using var active = await OkAsync(UserRole.Administration, "list_contracts", ("status", "Active"), ("max_results", 100));
        var longest = active.Json.GetProperty("items").EnumerateArray().Last().GetProperty("id").GetInt32();

        Reply? last = null;
        for (var i = 0; i < 5; i++)
        {
            last?.Dispose();
            last = await CallAsync(UserRole.Administration, "renew_contract", ("contract_id", longest), ("months", 36));
            if (last.IsError) break;
        }

        Assert.Equal("VALIDATION_ERROR", last!.Error);
        Assert.Contains("already renewed", last.Message);
        last.Dispose();
    }

    // ---------- permissions and annotations ----------

    [Fact]
    public async Task ToolsOutsideTheRole_AreUnknown_Scenario12()
    {
        await using var admin = await server.ConnectAsync(UserRole.Administration);
        await using var planner = await server.ConnectAsync(UserRole.Planner);

        var schedule = await Assert.ThrowsAsync<McpProtocolException>(() =>
            admin.CallToolAsync("schedule_intervention", Args(("intervention_id", 1), ("technician_id", 1), ("start", "2026-11-03T09:00:00Z"))).AsTask());
        var renew = await Assert.ThrowsAsync<McpProtocolException>(() => planner.CallToolAsync("renew_contract", Args(("contract_id", 1))).AsTask());
        var practice = await Assert.ThrowsAsync<McpProtocolException>(() =>
            planner.CallToolAsync("create_practice", Args(("customer_id", 1), ("type", "Quote"), ("description", "x"))).AsTask());

        Assert.All([schedule, renew, practice], ex => Assert.Contains("Unknown tool", ex.Message));
    }

    [Theory]
    [InlineData(UserRole.Planner)]
    [InlineData(UserRole.Administration)]
    public async Task ReadOnlyHint_MarksExactlyTheWriteToolsAsNotReadOnly(UserRole role)
    {
        await using var client = await server.ConnectAsync(role);

        foreach (var tool in await client.ListToolsAsync())
        {
            var readOnly = tool.ProtocolTool.Annotations?.ReadOnlyHint;
            Assert.NotNull(readOnly);   // every tool states it explicitly: the harness asks for confirmation unless it is true
            Assert.Equal(!WriteToolNames.Contains(tool.Name), readOnly);
        }
    }
}
