using Crm.Data;
using Crm.Mapping;
using Crm.Models;
using Crm.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Crm.Services.Plants;

public class PlantService(CrmDbContext context, TimeProvider timeProvider) : IPlantService
{
    public const int DefaultWithinDays = 30;
    public const int MaxWithinDays = 365;
    public const int DefaultMaxResults = 20;
    public const int MaxResultsLimit = 50;

    public async Task<ServiceResult<PlantCheckListModel>> ListExpiringChecksAsync(
        int withinDays = DefaultWithinDays, bool includeOverdue = true, int maxResults = DefaultMaxResults, CancellationToken cancellationToken = default)
    {
        if (withinDays is < 1 or > MaxWithinDays)
            return ServiceResult<PlantCheckListModel>.Fail(ErrorCode.ValidationError, $"withinDays must be between 1 and {MaxWithinDays}.");

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var limit = today.AddDays(withinDays);
        var query = context.Plants.AsNoTracking().Where(p => p.NextCheckDue != null && p.NextCheckDue <= limit);
        if (!includeOverdue) query = query.Where(p => p.NextCheckDue >= today);

        var total = await query.CountAsync(cancellationToken);
        var plants = await query
            .Include(p => p.Site).ThenInclude(s => s.Customer)
            .OrderBy(p => p.NextCheckDue).ThenBy(p => p.Id)
            .Take(Math.Clamp(maxResults, 1, MaxResultsLimit))
            .ToListAsync(cancellationToken);

        var plantIds = plants.Select(p => p.Id).ToList();
        var openByPlant = await context.Interventions
            .Where(i => plantIds.Contains(i.PlantId)
                        && (i.Status == InterventionStatus.Requested || i.Status == InterventionStatus.Planned || i.Status == InterventionStatus.InProgress))
            .GroupBy(i => i.PlantId)
            .Select(g => new { PlantId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.PlantId, x => x.Count, cancellationToken);
        return ServiceResult<PlantCheckListModel>.Ok(new PlantCheckListModel
        {
            TotalCount = total,
            Items = plants.Select(p => p.ToCheckItem(today, openByPlant.GetValueOrDefault(p.Id))).ToList()
        });
    }
}
