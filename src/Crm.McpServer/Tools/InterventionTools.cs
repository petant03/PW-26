using System.ComponentModel;
using Crm.McpServer.Roles;
using Crm.Models;
using Crm.Services.Interventions;
using Crm.Shared;
using Crm.Shared.Enums;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Crm.McpServer.Tools;

[McpServerToolType]
public class InterventionTools(IInterventionService interventions)
{
    [McpServerTool(Name = "list_interventions", ReadOnly = true, Idempotent = true)]
    [Description(
        "List maintenance interventions, sorted by expiration date (earliest first). All filters are optional and combine. " +
        "An intervention is 'Requested' until a technician and a time are assigned; only then it becomes 'Planned'. " +
        "Returns totalCount and up to max_results items with customer, site, plant, type, priority, status, required skill, " +
        "estimated minutes, expiration date, scheduled start/end and assigned technician.")]
    [AllowedRoles(UserRole.Planner, UserRole.Administration)]
    public async Task<CallToolResult> ListInterventions(
        [Description("Status: Requested, Planned, InProgress, Completed or Cancelled.")] string? status = null,
        [Description("Priority: Low, Normal, High or Urgent.")] string? priority = null,
        [Description("Only interventions that have no technician yet and are not cancelled (i.e. still to be scheduled).")] bool unassigned_only = false,
        [Description("Only interventions assigned to this technician id.")] int? technician_id = null,
        [Description("Only interventions scheduled on or after this instant (ISO 8601, e.g. '2026-10-26' or '2026-10-26T09:00:00Z'; UTC if no zone).")] string? scheduled_from = null,
        [Description("Only interventions scheduled before this instant (ISO 8601). Must be later than scheduled_from.")] string? scheduled_to = null,
        [Description("Only interventions whose expiration date is before this instant (ISO 8601). Use it for 'expiring this week'.")] string? expires_before = null,
        [Description("Maximum number of interventions to return (default 20, max 50).")] int max_results = InterventionService.DefaultMaxResults,
        CancellationToken cancellationToken = default)
    {
        if (!ToolArgs.TryParseEnum<InterventionStatus>(status, nameof(status), out var parsedStatus, out var error)) return error;
        if (!ToolArgs.TryParseEnum<InterventionPriority>(priority, nameof(priority), out var parsedPriority, out error)) return error;
        if (!ToolArgs.TryParseInstant(scheduled_from, nameof(scheduled_from), out var from, out error)) return error;
        if (!ToolArgs.TryParseInstant(scheduled_to, nameof(scheduled_to), out var to, out error)) return error;
        if (!ToolArgs.TryParseInstant(expires_before, nameof(expires_before), out var expires, out error)) return error;

        var filter = new InterventionFilter
        {
            Status = parsedStatus,
            Priority = parsedPriority,
            UnassignedOnly = unassigned_only,
            TechnicianId = technician_id,
            ScheduledFrom = from,
            ScheduledTo = to,
            ExpiresBefore = expires
        };
        return ToolResults.From(await interventions.ListAsync(filter, max_results, cancellationToken));
    }

    [McpServerTool(Name = "get_intervention", ReadOnly = true, Idempotent = true)]
    [Description(
        "Get one intervention by id, whatever its status, with the same fields as list_interventions. " +
        "Use it to check an intervention the user names by number instead of searching the list. Fails with NOT_FOUND if the id does not exist.")]
    [AllowedRoles(UserRole.Planner, UserRole.Administration)]
    public async Task<CallToolResult> GetIntervention(
        [Description("Intervention id (as returned by list_interventions). Not a plant, contract, customer or technician id.")] int intervention_id,
        CancellationToken cancellationToken = default) =>
        ToolResults.From(await interventions.GetAsync(intervention_id, cancellationToken));

    [McpServerTool(Name = "create_intervention", ReadOnly = false, Destructive = false, Idempotent = false)]
    [Description(
        "WRITE. Create a new intervention request on a plant. It starts as 'Requested', with no technician and no time, " +
        "and needs schedule_intervention afterwards. The required skill follows the plant type. " +
        "Fails with CONTRACT_EXPIRED if the plant's contract is expired or cancelled (Administration must renew it first) " +
        "and with VALIDATION_ERROR if an identical open intervention already exists.")]
    [AllowedRoles(UserRole.Planner)]
    public async Task<CallToolResult> CreateIntervention(
        [Description("Plant id (an impianto, not an intervention id), as returned by list_expiring_plant_checks or get_contract_details.")] int plant_id,
        [Description("Type: Scheduled, Fault or Inspection.")] string type,
        [Description("Expiration date-time (ISO 8601): the intervention must end by then. Must be in the future.")] string expiration_date,
        [Description("What has to be done (max 500 characters). Required.")] string description,
        [Description("Estimated duration in minutes (15-480, default 60).")] int estimated_minutes = 60,
        [Description("Priority: Low, Normal, High or Urgent (default Normal).")] string? priority = null,
        CancellationToken cancellationToken = default)
    {
        if (!ToolArgs.TryParseRequiredEnum<InterventionType>(type, nameof(type), out var parsedType, out var error)) return error;
        if (!ToolArgs.TryParseEnum<InterventionPriority>(priority, nameof(priority), out var parsedPriority, out error)) return error;
        if (!ToolArgs.TryParseRequiredInstant(expiration_date, nameof(expiration_date), out var expiration, out error)) return error;

        var request = new CreateInterventionRequest
        {
            PlantId = plant_id,
            Type = parsedType,
            Priority = parsedPriority ?? InterventionPriority.Normal,
            EstimatedMinutes = estimated_minutes,
            ExpirationDate = expiration,
            Description = description
        };
        return ToolResults.From(await interventions.CreateAsync(request, cancellationToken));
    }

    [McpServerTool(Name = "schedule_intervention", ReadOnly = false, Destructive = false, Idempotent = false)]
    [Description(
        "WRITE. Assign a technician and a start time to an intervention that is 'Requested'; it becomes 'Planned'. " +
        "The end is start + estimated minutes. Rules: the technician must be active and have the required skill, work inside their hours " +
        "(UTC, weekdays), not be absent or already busy, and the end must not be after the intervention's expiration date. " +
        "On failure the error lists qualified technicians or free slots; use get_technician_availability to find a slot first.")]
    [AllowedRoles(UserRole.Planner)]
    public async Task<CallToolResult> ScheduleIntervention(
        [Description("Intervention id, as returned by list_interventions. It must be 'Requested'.")] int intervention_id,
        [Description("Technician id, as returned by list_technicians.")] int technician_id,
        [Description("Start date-time (ISO 8601, e.g. '2026-10-26T09:00:00Z'; UTC if no zone). Must not be in the past.")] string start,
        CancellationToken cancellationToken = default)
    {
        if (!ToolArgs.TryParseRequiredInstant(start, nameof(start), out var startAt, out var error)) return error;
        return ToolResults.From(await interventions.ScheduleAsync(intervention_id, technician_id, startAt, cancellationToken));
    }

    [McpServerTool(Name = "reschedule_intervention", ReadOnly = false, Destructive = false, Idempotent = false)]
    [Description(
        "WRITE. Move an intervention that is 'Planned' to a new start time, optionally with a different technician. " +
        "Same rules as schedule_intervention. Interventions that are Requested, InProgress, Completed or Cancelled cannot be moved.")]
    [AllowedRoles(UserRole.Planner)]
    public async Task<CallToolResult> RescheduleIntervention(
        [Description("Intervention id, as returned by list_interventions. It must be 'Planned'.")] int intervention_id,
        [Description("New start date-time (ISO 8601, UTC if no zone). Must not be in the past.")] string new_start,
        [Description("Assign this technician id instead of the current one. Omit to keep the same technician.")] int? technician_id = null,
        CancellationToken cancellationToken = default)
    {
        if (!ToolArgs.TryParseRequiredInstant(new_start, nameof(new_start), out var startAt, out var error)) return error;
        return ToolResults.From(await interventions.RescheduleAsync(intervention_id, startAt, technician_id, cancellationToken));
    }
}