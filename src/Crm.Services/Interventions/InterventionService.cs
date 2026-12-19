using System.Globalization;
using Crm.Data;
using Crm.Entities;
using Crm.Mapping;
using Crm.Models;
using Crm.Services.Contracts;
using Crm.Services.Technicians;
using Crm.Shared;
using Crm.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Crm.Services.Interventions;

/// <summary>
/// Regole di programmazione: 1 nessuna sovrapposizione, 2 competenza, 3 orario di lavoro e assenze,
/// 4 non oltre <c>ExpirationDate</c>, 6 solo gli interventi <c>Planned</c> si spostano.
/// Gli orari sono UTC, come nel resto del sistema.
/// </summary>
public class InterventionService(CrmDbContext context, ITechnicianService technicians, TimeProvider timeProvider) : IInterventionService
{
    public const int DefaultMaxResults = 20;
    public const int MaxResultsLimit = 50;
    public const int MinEstimatedMinutes = 15;
    public const int MaxEstimatedMinutes = 480;
    public const int MaxDescriptionLength = 500;

    private const int MaxSuggestedSlots = 3;

    // ---------- reading ----------

    public async Task<ServiceResult<InterventionListModel>> ListAsync(
        InterventionFilter filter, int maxResults = DefaultMaxResults, CancellationToken cancellationToken = default)
    {
        if (filter.ScheduledFrom is { } from && filter.ScheduledTo is { } to && from >= to)
            return ServiceResult<InterventionListModel>.Fail(ErrorCode.ValidationError, "ScheduledFrom must be earlier than ScheduledTo.");

        var query = context.Interventions.AsNoTracking().AsQueryable();
        if (filter.Status is { } status) query = query.Where(i => i.Status == status);
        if (filter.Priority is { } priority) query = query.Where(i => i.Priority == priority);
        if (filter.TechnicianId is { } technicianId) query = query.Where(i => i.TechnicianId == technicianId);
        if (filter.UnassignedOnly)
        {
            query = query.Where(i => i.TechnicianId == null);
            if (filter.Status is null) query = query.Where(i => i.Status != InterventionStatus.Cancelled);
        }
        if (filter.ScheduledFrom is { } scheduledFrom) query = query.Where(i => i.ScheduledEnd > scheduledFrom);
        if (filter.ScheduledTo is { } scheduledTo) query = query.Where(i => i.ScheduledStart < scheduledTo);
        if (filter.ExpiresBefore is { } expiresBefore) query = query.Where(i => i.ExpirationDate < expiresBefore);

        var total = await query.CountAsync(cancellationToken);
        var items = await WithDetails(query)
            .OrderBy(i => i.ExpirationDate).ThenBy(i => i.Id)
            .Take(Math.Clamp(maxResults, 1, MaxResultsLimit))
            .ToListAsync(cancellationToken);

        return ServiceResult<InterventionListModel>.Ok(new InterventionListModel
        {
            TotalCount = total,
            Items = items.Select(i => i.ToListItem()).ToList()
        });
    }

    public async Task<ServiceResult<InterventionListItemModel>> GetAsync(int interventionId, CancellationToken cancellationToken = default)
    {
        var entity = await WithDetails(context.Interventions.AsNoTracking()).FirstOrDefaultAsync(i => i.Id == interventionId, cancellationToken);
        return entity is null ? NotFound(interventionId) : ServiceResult<InterventionListItemModel>.Ok(entity.ToListItem());
    }

    // ---------- creation ----------

    public async Task<ServiceResult<InterventionListItemModel>> CreateAsync(
        CreateInterventionRequest request, CancellationToken cancellationToken = default)
    {
        var description = request.Description?.Trim() ?? string.Empty;
        if (description.Length is 0 or > MaxDescriptionLength)
            return Invalid($"The description is required and at most {MaxDescriptionLength} characters long.");
        if (request.EstimatedMinutes is < MinEstimatedMinutes or > MaxEstimatedMinutes)
            return Invalid($"EstimatedMinutes must be between {MinEstimatedMinutes} and {MaxEstimatedMinutes}.");
        if (request.ExpirationDate <= timeProvider.GetUtcNow())
            return Invalid("ExpirationDate must be in the future.");
        if (!Enum.IsDefined(request.Type) || !Enum.IsDefined(request.Priority))
            return Invalid("Unknown intervention type or priority.");

        var plant = await context.Plants
            .Include(p => p.Contract).ThenInclude(c => c!.Customer)
            .FirstOrDefaultAsync(p => p.Id == request.PlantId, cancellationToken);
        if (plant is null)
            return ServiceResult<InterventionListItemModel>.Fail(ErrorCode.NotFound, $"Plant {request.PlantId} does not exist.");

        var duplicateId = await context.Interventions
            .Where(i => i.PlantId == plant.Id && i.Type == request.Type && i.Description == description
                        && (i.Status == InterventionStatus.Requested || i.Status == InterventionStatus.Planned || i.Status == InterventionStatus.InProgress))
            .Select(i => (int?)i.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (duplicateId is { } existing)
            return Invalid($"An identical open intervention already exists (id {existing}); schedule it instead of creating another.");
        // Rule 5: a contract that is no longer usable must be renewed by Administration first
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        if (plant.Contract is { } contract && !ContractRules.IsUsable(contract, today))
        {
            var state = contract.Status == ContractStatus.Cancelled ? "cancelled" : $"expired on {contract.EndDate:yyyy-MM-dd}";
            return ServiceResult<InterventionListItemModel>.Fail(ErrorCode.ContractExpired,
                $"Contract {contract.Id} of {contract.Customer.Name} is {state}. Administration must renew it before a new intervention can be created for plant {plant.Id}.");
        }

        var skillName = SkillNames.For(plant.Type);
        var skill = await context.Skills.FirstOrDefaultAsync(s => s.Name == skillName, cancellationToken);
        if (skill is null)
            throw new InvalidOperationException($"Skill '{skillName}' is missing from the database.");

        var intervention = new Intervention
        {
            PlantId = plant.Id,
            ContractId = plant.ContractId,
            Type = request.Type,
            Priority = request.Priority,
            Status = InterventionStatus.Requested,
            RequiredSkillId = skill.Id,
            EstimatedMinutes = request.EstimatedMinutes,
            ExpirationDate = request.ExpirationDate,
            Description = description
        };
        context.Interventions.Add(intervention);
        await context.SaveChangesAsync(cancellationToken);
        return await GetAsync(intervention.Id, cancellationToken);
    }

    // ---------- scheduling ----------

    public async Task<ServiceResult<InterventionListItemModel>> ScheduleAsync(
        int interventionId, int technicianId, DateTimeOffset start, CancellationToken cancellationToken = default)
    {
        var intervention = await LoadTrackedAsync(interventionId, cancellationToken);
        if (intervention is null) return NotFound(interventionId);
        if (intervention.Status != InterventionStatus.Requested)
            return ServiceResult<InterventionListItemModel>.Fail(ErrorCode.InvalidStatusTransition, intervention.Status switch
            {
                InterventionStatus.Planned => $"Intervention {interventionId} is already Planned; use reschedule_intervention to move it.",
                _ => $"Intervention {interventionId} is {intervention.Status} and cannot be scheduled."
            });

        return await AssignAsync(intervention, technicianId, start, cancellationToken);
    }

    public async Task<ServiceResult<InterventionListItemModel>> RescheduleAsync(
        int interventionId, DateTimeOffset newStart, int? technicianId = null, CancellationToken cancellationToken = default)
    {
        var intervention = await LoadTrackedAsync(interventionId, cancellationToken);
        if (intervention is null) return NotFound(interventionId);
        if (intervention.Status != InterventionStatus.Planned)   // rule 6, and Requested must be scheduled first
            return ServiceResult<InterventionListItemModel>.Fail(ErrorCode.InvalidStatusTransition, intervention.Status switch
            {
                InterventionStatus.Requested => $"Intervention {interventionId} is not scheduled yet; use schedule_intervention.",
                _ => $"Intervention {interventionId} is {intervention.Status} and can no longer be moved."
            });

        return await AssignAsync(intervention, technicianId ?? intervention.TechnicianId!.Value, newStart, cancellationToken);
    }

    private async Task<ServiceResult<InterventionListItemModel>> AssignAsync(
        Intervention intervention, int technicianId, DateTimeOffset start, CancellationToken cancellationToken)
    {
        var technician = await context.Technicians
            .Include(t => t.Skills).ThenInclude(s => s.Skill)
            .FirstOrDefaultAsync(t => t.Id == technicianId, cancellationToken);
        if (technician is null)
            return ServiceResult<InterventionListItemModel>.Fail(ErrorCode.NotFound, $"Technician {technicianId} does not exist.");
        if (start < timeProvider.GetUtcNow())
            return Invalid("The start must not be in the past.");

        var slot = new DateRange(start, start.AddMinutes(intervention.EstimatedMinutes));
        var error = await CheckAssignmentAsync(intervention, technician, slot, cancellationToken);
        if (error is not null)
            return ServiceResult<InterventionListItemModel>.Fail(error.Code, error.Message);

        intervention.Technician = technician;
        intervention.TechnicianId = technician.Id;
        intervention.ScheduledStart = slot.Start;
        intervention.ScheduledEnd = slot.End;
        intervention.Status = InterventionStatus.Planned;
        await context.SaveChangesAsync(cancellationToken);
        return ServiceResult<InterventionListItemModel>.Ok(intervention.ToListItem());
    }

    /// <summary>Applica le regole 2, 4, 3 e 1, in quest'ordine; restituisce il primo errore.</summary>
    private async Task<ServiceError?> CheckAssignmentAsync(
        Intervention intervention, Technician technician, DateRange slot, CancellationToken cancellationToken)
    {
        if (!technician.IsActive)
            return new(ErrorCode.TechnicianUnavailable, $"Technician {technician.Id} ({technician.FullName}) is not active.");

        // Rule 2: skill
        if (!technician.Skills.Any(s => s.SkillId == intervention.RequiredSkillId))
        {
            var skillName = (await context.Skills.FirstAsync(s => s.Id == intervention.RequiredSkillId, cancellationToken)).Name;
            var qualified = await context.Technicians
                .Where(t => t.IsActive && t.Skills.Any(s => s.SkillId == intervention.RequiredSkillId))
                .OrderBy(t => t.FullName)
                .Select(t => new { t.Id, t.FullName })
                .ToListAsync(cancellationToken);
            return new(ErrorCode.SkillMismatch,
                $"Technician {technician.Id} ({technician.FullName}) does not have the required skill '{skillName}'. " +
                $"Active technicians with this skill: {string.Join(", ", qualified.Select(t => $"{t.Id} ({t.FullName})"))}.");
        }

        // Rule 4: expiration
        if (slot.End > intervention.ExpirationDate)
            return new(ErrorCode.ExpirationDateExceeded,
                $"The intervention would end at {Format(slot.End)} UTC, after its expiration date {Format(intervention.ExpirationDate)} UTC.");

        // Rule 3: working hours
        var day = DateOnly.FromDateTime(slot.Start.UtcDateTime);
        if (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return new(ErrorCode.TechnicianUnavailable, $"{day:yyyy-MM-dd} is a {day.DayOfWeek}: technicians do not work on weekends.");
        var workday = new DateRange(
            new DateTimeOffset(day.ToDateTime(technician.WorkStart), TimeSpan.Zero),
            new DateTimeOffset(day.ToDateTime(technician.WorkEnd), TimeSpan.Zero));
        if (!workday.Contains(slot))
            return new(ErrorCode.TechnicianUnavailable,
                $"The slot {Format(slot.Start)}-{Format(slot.End)} UTC is outside the working hours of technician {technician.Id} " +
                $"({technician.WorkStart:HH\\:mm}-{technician.WorkEnd:HH\\:mm} UTC).");

        // Rule 3: absences
        var absence = await context.TechnicianAbsences
            .Where(a => a.TechnicianId == technician.Id && a.From < slot.End && a.To > slot.Start)
            .OrderBy(a => a.From)
            .FirstOrDefaultAsync(cancellationToken);
        if (absence is not null)
            return new(ErrorCode.TechnicianUnavailable,
                $"Technician {technician.Id} ({technician.FullName}) is absent ({absence.Reason}) from {Format(absence.From)} to {Format(absence.To)} UTC." +
                await SuggestSlotsAsync(technician.Id, day, intervention.EstimatedMinutes, cancellationToken));

        // Rule 1: overlaps
        var other = await context.Interventions
            .Where(i => i.Id != intervention.Id && i.TechnicianId == technician.Id && i.Status != InterventionStatus.Cancelled
                        && i.ScheduledStart < slot.End && i.ScheduledEnd > slot.Start)
            .OrderBy(i => i.ScheduledStart)
            .FirstOrDefaultAsync(cancellationToken);
        if (other is not null)
            return new(ErrorCode.TechnicianUnavailable,
                $"Technician {technician.Id} ({technician.FullName}) already has intervention {other.Id} from " +
                $"{Format(other.ScheduledStart!.Value)} to {Format(other.ScheduledEnd!.Value)} UTC." +
                await SuggestSlotsAsync(technician.Id, day, intervention.EstimatedMinutes, cancellationToken));

        return null;
    }

    /// <summary>Aiuta chi legge l'errore a correggersi: fasce libere dello stesso giorno, se ce ne sono.</summary>
    private async Task<string> SuggestSlotsAsync(int technicianId, DateOnly day, int minutes, CancellationToken cancellationToken)
    {
        var availability = await technicians.GetAvailabilityAsync(technicianId, day, Math.Max(minutes, TechnicianService.MinMinimumMinutes), cancellationToken);
        if (!availability.IsSuccess || availability.Value.FreeSlots.Count == 0)
            return " No free slot long enough on that day.";
        var slots = availability.Value.FreeSlots.Take(MaxSuggestedSlots).Select(s => $"{Format(s.Start)[11..]}-{Format(s.End)[11..]}");
        return $" Free slots on that day (UTC): {string.Join(", ", slots)}.";
    }

    // ---------- helpers ----------

    private Task<Intervention?> LoadTrackedAsync(int interventionId, CancellationToken cancellationToken) =>
        WithDetails(context.Interventions).FirstOrDefaultAsync(i => i.Id == interventionId, cancellationToken);

    private static IQueryable<Intervention> WithDetails(IQueryable<Intervention> query) =>
        query.Include(i => i.Plant).ThenInclude(p => p.Site).ThenInclude(s => s.Customer)
            .Include(i => i.RequiredSkill)
            .Include(i => i.Technician);

    private static string Format(DateTimeOffset value) => value.UtcDateTime.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static ServiceResult<InterventionListItemModel> NotFound(int interventionId) =>
        ServiceResult<InterventionListItemModel>.Fail(ErrorCode.NotFound, $"Intervention {interventionId} does not exist.");

    private static ServiceResult<InterventionListItemModel> Invalid(string message) =>
        ServiceResult<InterventionListItemModel>.Fail(ErrorCode.ValidationError, message);
}
