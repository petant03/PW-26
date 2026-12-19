using System.ComponentModel;
using Crm.McpServer.Roles;
using Crm.Models;
using Crm.Services.Contracts;
using Crm.Shared;
using Crm.Shared.Enums;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Crm.McpServer.Tools;

[McpServerToolType]
public class ContractTools(IContractService contracts)
{
    [McpServerTool(Name = "list_contracts", ReadOnly = true, Idempotent = true)]
    [Description(
        "List maintenance contracts, sorted by end date (earliest first). Status is the effective one: a contract whose end date has passed " +
        "is 'Expired'. Each item has customer, type, status, start/end date, daysToExpiry (negative = already expired), SLA hours, annual fee and plant count.")]
    [AllowedRoles(UserRole.Administration)]
    public async Task<CallToolResult> ListContracts(
        [Description("Status: Active, Expired or Cancelled.")] string? status = null,
        [Description("Only contracts of this customer id.")] int? customer_id = null,
        [Description("Only active contracts ending within this many days from today (1-365). Cannot be combined with another status than Active.")] int? expiring_within_days = null,
        [Description("Maximum number of contracts to return (default 20, max 50).")] int max_results = ContractService.DefaultMaxResults,
        CancellationToken cancellationToken = default)
    {
        if (!ToolArgs.TryParseEnum<ContractStatus>(status, nameof(status), out var parsedStatus, out var error)) return error;
        var filter = new ContractFilter { Status = parsedStatus, CustomerId = customer_id, ExpiringWithinDays = expiring_within_days };
        return ToolResults.From(await contracts.ListAsync(filter, max_results, cancellationToken));
    }

    [McpServerTool(Name = "get_contract_details", ReadOnly = true, Idempotent = true)]
    [Description("Get one contract with the plants it covers and the number of its open interventions (Requested, Planned or InProgress).")]
    [AllowedRoles(UserRole.Administration)]
    public async Task<CallToolResult> GetContractDetails(
        [Description("Contract id, as returned by list_contracts.")] int contract_id,
        CancellationToken cancellationToken = default) =>
        ToolResults.From(await contracts.GetAsync(contract_id, cancellationToken));

    [McpServerTool(Name = "renew_contract", ReadOnly = false, Destructive = false, Idempotent = false)]
    [Description(
        "WRITE. Renew a contract for a number of months and make it 'Active'. A contract still valid is extended from its end date; " +
        "an expired one restarts from today. Not idempotent: renewing twice extends twice (the end date cannot go beyond 5 years from today). " +
        "A cancelled contract cannot be renewed.")]
    [AllowedRoles(UserRole.Administration)]
    public async Task<CallToolResult> RenewContract(
        [Description("Contract id, as returned by list_contracts (the contract's own id, not the customer id).")] int contract_id,
        [Description("Months to add (1-36, default 12).")] int months = ContractService.DefaultRenewalMonths,
        [Description("New annual fee in euro; omit to keep the current one.")] decimal? annual_fee = null,
        CancellationToken cancellationToken = default) =>
        ToolResults.From(await contracts.RenewAsync(contract_id, months, annual_fee, cancellationToken));
}