using System.ComponentModel;
using Crm.McpServer.Roles;
using Crm.Models;
using Crm.Services.Practices;
using Crm.Shared;
using Crm.Shared.Enums;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Crm.McpServer.Tools;

[McpServerToolType]
public class PracticeTools(IPracticeService practices)
{
    [McpServerTool(Name = "list_practices", ReadOnly = true, Idempotent = true)]
    [Description(
        "List administrative practices (quotes, renewals, complaints, disputes), sorted by expiration date (earliest first). " +
        "Closed practices are left out unless include_closed is true or status is Closed. Each item has customer, type, status, opened date, " +
        "expiration date, daysToExpiry (negative = overdue) and isOverdue.")]
    [AllowedRoles(UserRole.Administration)]
    public async Task<CallToolResult> ListPractices(
        [Description("Status: Open, InProgress or Closed. Takes precedence over include_closed.")] string? status = null,
        [Description("Type: Quote, Renewal, Complaint or Dispute.")] string? type = null,
        [Description("Only practices of this customer id.")] int? customer_id = null,
        [Description("Only practices not closed that expire within this many days from today (1-365), including those already overdue.")] int? expiring_within_days = null,
        [Description("Also list closed practices (default false).")] bool include_closed = false,
        [Description("Maximum number of practices to return (default 20, max 50).")] int max_results = PracticeService.DefaultMaxResults,
        CancellationToken cancellationToken = default)
    {
        if (!ToolArgs.TryParseEnum<PracticeStatus>(status, nameof(status), out var parsedStatus, out var error)) return error;
        if (!ToolArgs.TryParseEnum<PracticeType>(type, nameof(type), out var parsedType, out error)) return error;
        var filter = new PracticeFilter
        {
            Status = parsedStatus, Type = parsedType, CustomerId = customer_id,
            ExpiringWithinDays = expiring_within_days, IncludeClosed = include_closed
        };
        return ToolResults.From(await practices.ListAsync(filter, max_results, cancellationToken));
    }

    [McpServerTool(Name = "create_practice", ReadOnly = false, Destructive = false, Idempotent = false)]
    [Description(
        "WRITE. Open a new administrative practice for a customer, in status 'Open'. " +
        "Fails with VALIDATION_ERROR if an identical practice (same customer, type and description) is already open.")]
    [AllowedRoles(UserRole.Administration)]
    public async Task<CallToolResult> CreatePractice(
        [Description("Customer id, as returned by search_customers.")] int customer_id,
        [Description("Type: Quote, Renewal, Complaint or Dispute.")] string type,
        [Description("What the practice is about (max 500 characters). Required.")] string description,
        [Description("Expiration date-time (ISO 8601, must be in the future). Default: 30 days from now.")] string? expiration_date = null,
        CancellationToken cancellationToken = default)
    {
        if (!ToolArgs.TryParseRequiredEnum<PracticeType>(type, nameof(type), out var parsedType, out var error)) return error;
        if (!ToolArgs.TryParseInstant(expiration_date, nameof(expiration_date), out var expiration, out error)) return error;

        var request = new CreatePracticeRequest { CustomerId = customer_id, Type = parsedType, Description = description, ExpirationDate = expiration };
        return ToolResults.From(await practices.CreateAsync(request, cancellationToken));
    }
}