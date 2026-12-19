using Crm.Data;
using Crm.Entities;
using Crm.Mapping;
using Crm.Models;
using Crm.Shared;
using Crm.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Crm.Services.Technicians;

public class TechnicianService(CrmDbContext context) : ITechnicianService
{
    public const int DefaultMinimumMinutes = 30;
    public const int MinMinimumMinutes = 15;
    public const int MaxMinimumMinutes = 480;

    public async Task<ServiceResult<IReadOnlyList<TechnicianListItemModel>>> ListAsync(
        string? skillName = null, bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var query = context.Technicians.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(skillName))
        {
            var name = skillName.Trim();
            var skillNames = await context.Skills.Select(s => s.Name).OrderBy(n => n).ToListAsync(cancellationToken);
            var match = skillNames.FirstOrDefault(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
            if (match is null)
                return ServiceResult<IReadOnlyList<TechnicianListItemModel>>.Fail(
                    ErrorCode.ValidationError, $"Unknown skill '{name}'. Available skills: {string.Join(", ", skillNames)}.");
            query = query.Where(t => t.Skills.Any(s => s.Skill.Name == match));
        }

        if (activeOnly) query = query.Where(t => t.IsActive);

        var technicians = await query
            .Include(t => t.Skills).ThenInclude(s => s.Skill)
            .OrderBy(t => t.FullName)
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<TechnicianListItemModel>>.Ok(technicians.Select(t => t.ToListItem()).ToList());
    }

    public async Task<ServiceResult<TechnicianAvailabilityModel>> GetAvailabilityAsync(
        int technicianId, DateOnly date, int minimumMinutes = DefaultMinimumMinutes, CancellationToken cancellationToken = default)
    {
        if (minimumMinutes is < MinMinimumMinutes or > MaxMinimumMinutes)
            return ServiceResult<TechnicianAvailabilityModel>.Fail(
                ErrorCode.ValidationError, $"minimumMinutes must be between {MinMinimumMinutes} and {MaxMinimumMinutes}.");

        var technician = await context.Technicians.AsNoTracking().FirstOrDefaultAsync(t => t.Id == technicianId, cancellationToken);
        if (technician is null)
            return ServiceResult<TechnicianAvailabilityModel>.Fail(ErrorCode.NotFound, $"Technician {technicianId} does not exist.");

        var result = new TechnicianAvailabilityModel { TechnicianId = technician.Id, FullName = technician.FullName, Date = date };
        if (!technician.IsActive)
            return Unavailable(result, UnavailabilityReason.Inactive);
        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return Unavailable(result, UnavailabilityReason.Weekend);

        var workday = WorkdayOf(technician, date);
        var minimum = TimeSpan.FromMinutes(minimumMinutes);

        var absences = (await context.TechnicianAbsences.AsNoTracking()
                .Where(a => a.TechnicianId == technicianId && a.From < workday.End && a.To > workday.Start)
                .Select(a => new { a.From, a.To })
                .ToListAsync(cancellationToken))
            .Select(a => new DateRange(a.From, a.To))
            .ToList();
        if (FreeSlotCalculator.Compute(workday, absences, TimeSpan.FromTicks(1)).Count == 0)
            return Unavailable(result, UnavailabilityReason.Absence);

        var interventions = (await context.Interventions.AsNoTracking()
                .Where(i => i.TechnicianId == technicianId && i.Status != InterventionStatus.Cancelled
                            && i.ScheduledStart < workday.End && i.ScheduledEnd > workday.Start)
                .Select(i => new { Start = i.ScheduledStart!.Value, End = i.ScheduledEnd!.Value })
                .ToListAsync(cancellationToken))
            .Select(i => new DateRange(i.Start, i.End));

        result.FreeSlots = FreeSlotCalculator.Compute(workday, absences.Concat(interventions), minimum)
            .Select(r => new TimeSlotModel { Start = r.Start, End = r.End })
            .ToList();
        return ServiceResult<TechnicianAvailabilityModel>.Ok(result);
    }

    private static DateRange WorkdayOf(Technician technician, DateOnly date) =>
        new(new DateTimeOffset(date.ToDateTime(technician.WorkStart), TimeSpan.Zero),
            new DateTimeOffset(date.ToDateTime(technician.WorkEnd), TimeSpan.Zero));

    private static ServiceResult<TechnicianAvailabilityModel> Unavailable(TechnicianAvailabilityModel result, UnavailabilityReason reason)
    {
        result.UnavailabilityReason = reason;
        return ServiceResult<TechnicianAvailabilityModel>.Ok(result);
    }
}
