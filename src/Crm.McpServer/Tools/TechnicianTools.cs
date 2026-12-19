using System.ComponentModel;
using Crm.McpServer.Roles;
using Crm.Services.Technicians;
using Crm.Shared;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Crm.McpServer.Tools;

[McpServerToolType]
public class TechnicianTools(ITechnicianService technicians)
{
    [McpServerTool(Name = "list_technicians", ReadOnly = true, Idempotent = true)]
    [Description("List technicians with their working hours (UTC) and skills, sorted by name. Only active technicians unless include_inactive is true.")]
    [AllowedRoles(UserRole.Planner)]
    public async Task<CallToolResult> ListTechnicians(
        [Description("Only technicians with this skill, e.g. 'Elettrica' or 'Idraulica'. Omit for all.")] string? skill = null,
        [Description("Also list technicians who are not active (default false).")] bool include_inactive = false,
        CancellationToken cancellationToken = default) =>
        ToolResults.From(await technicians.ListAsync(skill, activeOnly: !include_inactive, cancellationToken));

    [McpServerTool(Name = "get_technician_availability", ReadOnly = true, Idempotent = true)]
    [Description(
        "Get the free time slots (UTC) of one technician on one day, inside their working hours and outside absences and other interventions. " +
        "If there are none, unavailabilityReason says why: Inactive, Weekend or Absence.")]
    [AllowedRoles(UserRole.Planner)]
    public async Task<CallToolResult> GetTechnicianAvailability(
        [Description("Technician id, as returned by list_technicians.")] int technician_id,
        [Description("Day to check, format yyyy-MM-dd, e.g. '2026-10-26'.")] string date,
        [Description("Only slots at least this long, in minutes (15-480, default 30). Use the intervention's estimated minutes.")] int minimum_minutes = TechnicianService.DefaultMinimumMinutes,
        CancellationToken cancellationToken = default)
    {
        if (!ToolArgs.TryParseDate(date, nameof(date), out var day, out var error)) return error;
        return ToolResults.From(await technicians.GetAvailabilityAsync(technician_id, day, minimum_minutes, cancellationToken));
    }
}