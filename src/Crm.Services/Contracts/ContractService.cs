using Crm.Data;
using Crm.Entities;
using Crm.Mapping;
using Crm.Models;
using Crm.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Crm.Services.Contracts;

public class ContractService(CrmDbContext context, TimeProvider timeProvider) : IContractService
{
    public const int DefaultMaxResults = 20;
    public const int MaxResultsLimit = 50;
    public const int MaxExpiringWithinDays = 365;
    public const int DefaultRenewalMonths = 12;
    public const int MaxRenewalMonths = 36;
    public const int MaxHorizonYears = 5;
    public const decimal MaxAnnualFee = 1_000_000m;

    private DateOnly Today => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

    public async Task<ServiceResult<ContractListModel>> ListAsync(
        ContractFilter filter, int maxResults = DefaultMaxResults, CancellationToken cancellationToken = default)
    {
        var today = Today;
        if (filter.ExpiringWithinDays is { } days)
        {
            if (days is < 1 or > MaxExpiringWithinDays)
                return ServiceResult<ContractListModel>.Fail(ErrorCode.ValidationError, $"ExpiringWithinDays must be between 1 and {MaxExpiringWithinDays}.");
            if (filter.Status is not null and not ContractStatus.Active)
                return ServiceResult<ContractListModel>.Fail(ErrorCode.ValidationError, "ExpiringWithinDays only applies to Active contracts.");
        }

        var query = context.Contracts.AsNoTracking().AsQueryable();
        if (filter.CustomerId is { } customerId) query = query.Where(c => c.CustomerId == customerId);

        // Effective status: a contract still marked Active whose end date has passed counts as Expired
        switch (filter.Status)
        {
            case ContractStatus.Active:
                query = query.Where(c => c.Status == ContractStatus.Active && c.EndDate >= today);
                break;
            case ContractStatus.Expired:
                query = query.Where(c => c.Status == ContractStatus.Expired || (c.Status == ContractStatus.Active && c.EndDate < today));
                break;
            case ContractStatus.Cancelled:
                query = query.Where(c => c.Status == ContractStatus.Cancelled);
                break;
        }
        if (filter.ExpiringWithinDays is { } within)
        {
            var limit = today.AddDays(within);
            query = query.Where(c => c.Status == ContractStatus.Active && c.EndDate >= today && c.EndDate <= limit);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(c => c.Customer).Include(c => c.Plants)
            .OrderBy(c => c.EndDate).ThenBy(c => c.Id)
            .Take(Math.Clamp(maxResults, 1, MaxResultsLimit))
            .ToListAsync(cancellationToken);

        return ServiceResult<ContractListModel>.Ok(new ContractListModel
        {
            TotalCount = total,
            Items = items.Select(c => c.ToListItem(today)).ToList()
        });
    }

    public async Task<ServiceResult<ContractDetailsModel>> GetAsync(int contractId, CancellationToken cancellationToken = default)
    {
        var contract = await context.Contracts.AsNoTracking()
            .Include(c => c.Customer)
            .Include(c => c.Plants).ThenInclude(p => p.Site)
            .FirstOrDefaultAsync(c => c.Id == contractId, cancellationToken);
        if (contract is null)
            return ServiceResult<ContractDetailsModel>.Fail(ErrorCode.NotFound, $"Contract {contractId} does not exist.");

        var open = await context.Interventions.CountAsync(i => i.ContractId == contractId
            && (i.Status == InterventionStatus.Requested || i.Status == InterventionStatus.Planned || i.Status == InterventionStatus.InProgress),
            cancellationToken);
        return ServiceResult<ContractDetailsModel>.Ok(contract.ToDetails(Today, open));
    }

    public async Task<ServiceResult<ContractListItemModel>> RenewAsync(
        int contractId, int months = DefaultRenewalMonths, decimal? annualFee = null, CancellationToken cancellationToken = default)
    {
        if (months is < 1 or > MaxRenewalMonths)
            return Invalid($"months must be between 1 and {MaxRenewalMonths}.");
        if (annualFee is <= 0 or > MaxAnnualFee)
            return Invalid($"annualFee must be greater than 0 and at most {MaxAnnualFee:0}.");

        var contract = await context.Contracts
            .Include(c => c.Customer).Include(c => c.Plants)
            .FirstOrDefaultAsync(c => c.Id == contractId, cancellationToken);
        if (contract is null)
            return ServiceResult<ContractListItemModel>.Fail(ErrorCode.NotFound, $"Contract {contractId} does not exist.");
        if (contract.Status == ContractStatus.Cancelled)
            return ServiceResult<ContractListItemModel>.Fail(ErrorCode.InvalidStatusTransition,
                $"Contract {contractId} is cancelled and cannot be renewed; a new contract is needed.");

        var today = Today;
        var expired = !ContractRules.IsUsable(contract, today);
        var newStart = expired ? today : contract.StartDate;
        var newEnd = (expired ? today : contract.EndDate).AddMonths(months);
        if (newEnd > today.AddYears(MaxHorizonYears))
            return Invalid($"The renewal would end on {newEnd:yyyy-MM-dd}, more than {MaxHorizonYears} years from today; the contract looks already renewed.");

        contract.StartDate = newStart;
        contract.EndDate = newEnd;
        contract.Status = ContractStatus.Active;
        if (annualFee is { } fee) contract.AnnualFee = fee;
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult<ContractListItemModel>.Ok(contract.ToListItem(today));
    }

    private static ServiceResult<ContractListItemModel> Invalid(string message) =>
        ServiceResult<ContractListItemModel>.Fail(ErrorCode.ValidationError, message);
}
