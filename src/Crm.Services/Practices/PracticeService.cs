using Crm.Data;
using Crm.Entities;
using Crm.Mapping;
using Crm.Models;
using Crm.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Crm.Services.Practices;

public class PracticeService(CrmDbContext context, TimeProvider timeProvider) : IPracticeService
{
    public const int DefaultMaxResults = 20;
    public const int MaxResultsLimit = 50;
    public const int MaxExpiringWithinDays = 365;
    public const int DefaultDeadlineDays = 30;
    public const int MaxDescriptionLength = 500;

    public async Task<ServiceResult<PracticeListModel>> ListAsync(
        PracticeFilter filter, int maxResults = DefaultMaxResults, CancellationToken cancellationToken = default)
    {
        if (filter.ExpiringWithinDays is < 1 or > MaxExpiringWithinDays)
            return ServiceResult<PracticeListModel>.Fail(ErrorCode.ValidationError, $"ExpiringWithinDays must be between 1 and {MaxExpiringWithinDays}.");

        var now = timeProvider.GetUtcNow();
        var query = context.Practices.AsNoTracking().AsQueryable();
        if (filter.Status is { } status) query = query.Where(p => p.Status == status);
        else if (!filter.IncludeClosed) query = query.Where(p => p.Status != PracticeStatus.Closed);
        if (filter.Type is { } type) query = query.Where(p => p.Type == type);
        if (filter.CustomerId is { } customerId) query = query.Where(p => p.CustomerId == customerId);
        if (filter.ExpiringWithinDays is { } days)
        {
            var limit = now.AddDays(days);
            query = query.Where(p => p.Status != PracticeStatus.Closed && p.ExpirationDate <= limit);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(p => p.Customer)
            .OrderBy(p => p.ExpirationDate).ThenBy(p => p.Id)
            .Take(Math.Clamp(maxResults, 1, MaxResultsLimit))
            .ToListAsync(cancellationToken);

        return ServiceResult<PracticeListModel>.Ok(new PracticeListModel
        {
            TotalCount = total,
            Items = items.Select(p => p.ToListItem(now)).ToList()
        });
    }

    public async Task<ServiceResult<PracticeListItemModel>> GetAsync(int practiceId, CancellationToken cancellationToken = default)
    {
        var practice = await context.Practices.AsNoTracking().Include(p => p.Customer).FirstOrDefaultAsync(p => p.Id == practiceId, cancellationToken);
        return practice is null ? NotFound(practiceId) : ServiceResult<PracticeListItemModel>.Ok(practice.ToListItem(timeProvider.GetUtcNow()));
    }

    public async Task<ServiceResult<PracticeListItemModel>> CreateAsync(CreatePracticeRequest request, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var description = request.Description?.Trim() ?? string.Empty;
        if (description.Length is 0 or > MaxDescriptionLength)
            return Invalid($"The description is required and at most {MaxDescriptionLength} characters long.");
        if (!Enum.IsDefined(request.Type))
            return Invalid("Unknown practice type.");
        var expiration = request.ExpirationDate ?? now.AddDays(DefaultDeadlineDays);
        if (expiration <= now)
            return Invalid("ExpirationDate must be in the future.");

        if (!await context.Customers.AnyAsync(c => c.Id == request.CustomerId, cancellationToken))
            return ServiceResult<PracticeListItemModel>.Fail(ErrorCode.NotFound, $"Customer {request.CustomerId} does not exist.");

        var duplicateId = await context.Practices
            .Where(p => p.CustomerId == request.CustomerId && p.Type == request.Type && p.Description == description && p.Status != PracticeStatus.Closed)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (duplicateId is { } existing)
            return Invalid($"An identical open practice already exists (id {existing}); update it instead of creating another.");

        var practice = new Practice
        {
            CustomerId = request.CustomerId,
            Type = request.Type,
            Status = PracticeStatus.Open,
            OpenedAt = now,
            ExpirationDate = expiration,
            Description = description
        };
        context.Practices.Add(practice);
        await context.SaveChangesAsync(cancellationToken);
        return await GetAsync(practice.Id, cancellationToken);
    }

    public async Task<ServiceResult<PracticeListItemModel>> UpdateStatusAsync(
        int practiceId, PracticeStatus newStatus, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(newStatus))
            return Invalid("Unknown practice status.");

        var practice = await context.Practices.Include(p => p.Customer).FirstOrDefaultAsync(p => p.Id == practiceId, cancellationToken);
        if (practice is null) return NotFound(practiceId);

        if (practice.Status == newStatus)
            return ServiceResult<PracticeListItemModel>.Fail(ErrorCode.InvalidStatusTransition, $"Practice {practiceId} is already {newStatus}.");
        if (!IsAllowed(practice.Status, newStatus))
            return ServiceResult<PracticeListItemModel>.Fail(ErrorCode.InvalidStatusTransition,
                $"Practice {practiceId} cannot go from {practice.Status} to {newStatus}; a Closed practice must be reopened (Open) first.");

        practice.Status = newStatus;
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult<PracticeListItemModel>.Ok(practice.ToListItem(timeProvider.GetUtcNow()));
    }

    private static bool IsAllowed(PracticeStatus from, PracticeStatus to) => (from, to) switch
    {
        (PracticeStatus.Open, PracticeStatus.InProgress or PracticeStatus.Closed) => true,
        (PracticeStatus.InProgress, PracticeStatus.Open or PracticeStatus.Closed) => true,
        (PracticeStatus.Closed, PracticeStatus.Open) => true,
        _ => false
    };

    private static ServiceResult<PracticeListItemModel> NotFound(int practiceId) =>
        ServiceResult<PracticeListItemModel>.Fail(ErrorCode.NotFound, $"Practice {practiceId} does not exist.");

    private static ServiceResult<PracticeListItemModel> Invalid(string message) =>
        ServiceResult<PracticeListItemModel>.Fail(ErrorCode.ValidationError, message);
}
