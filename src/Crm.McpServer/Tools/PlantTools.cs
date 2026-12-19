using System.ComponentModel;
using Crm.McpServer.Roles;
using Crm.Services.Plants;
using Crm.Shared;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Crm.McpServer.Tools;

[McpServerToolType]
public class PlantTools(IPlantService plants)
{
    [McpServerTool(Name = "list_expiring_plant_checks", ReadOnly = true, Idempotent = true)]
    [Description(
        "List plants whose periodic check is due soon or already overdue, earliest first. Each item has customer, site, plant, " +
        "last check, next check due, daysToDue (negative = overdue), contractId and openInterventionCount " +
        "(interventions already open on that plant, to avoid creating duplicates).")]
    [AllowedRoles(UserRole.Planner)]
    public async Task<CallToolResult> ListExpiringPlantChecks(
        [Description("Include checks due within this many days from today (1-365, default 30).")] int within_days = PlantService.DefaultWithinDays,
        [Description("Also include checks that are already overdue (default true).")] bool include_overdue = true,
        [Description("Maximum number of plants to return (default 20, max 50).")] int max_results = PlantService.DefaultMaxResults,
        CancellationToken cancellationToken = default) =>
        ToolResults.From(await plants.ListExpiringChecksAsync(within_days, include_overdue, max_results, cancellationToken));
}
