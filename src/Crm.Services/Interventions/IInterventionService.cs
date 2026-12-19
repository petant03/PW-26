using Crm.Models;

namespace Crm.Services.Interventions;

public interface IInterventionService
{
    /// <summary>Elenca gli interventi per scadenza crescente; <paramref name="maxResults"/> è limitato a <see cref="InterventionService.MaxResultsLimit"/>.</summary>
    Task<ServiceResult<InterventionListModel>> ListAsync(
        InterventionFilter filter, int maxResults = InterventionService.DefaultMaxResults, CancellationToken cancellationToken = default);

    Task<ServiceResult<InterventionListItemModel>> GetAsync(int interventionId, CancellationToken cancellationToken = default);

    /// <summary>Crea un intervento in stato <c>Requested</c>, senza tecnico né data.</summary>
    Task<ServiceResult<InterventionListItemModel>> CreateAsync(CreateInterventionRequest request, CancellationToken cancellationToken = default);

    /// <summary>Assegna tecnico e orario di inizio a un intervento <c>Requested</c> (→ <c>Planned</c>). La fine è inizio + durata stimata.</summary>
    Task<ServiceResult<InterventionListItemModel>> ScheduleAsync(
        int interventionId, int technicianId, DateTimeOffset start, CancellationToken cancellationToken = default);

    /// <summary>Sposta un intervento <c>Planned</c>; senza <paramref name="technicianId"/> resta lo stesso tecnico.</summary>
    Task<ServiceResult<InterventionListItemModel>> RescheduleAsync(
        int interventionId, DateTimeOffset newStart, int? technicianId = null, CancellationToken cancellationToken = default);
}
