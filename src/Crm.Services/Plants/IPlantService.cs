using Crm.Models;

namespace Crm.Services.Plants;

public interface IPlantService
{
    /// <summary>
    /// Impianti con verifica periodica in scadenza entro <paramref name="withinDays"/> giorni, per scadenza crescente.
    /// Le verifiche già in ritardo compaiono per prime, a meno di <paramref name="includeOverdue"/> falso.
    /// </summary>
    Task<ServiceResult<PlantCheckListModel>> ListExpiringChecksAsync(
        int withinDays = PlantService.DefaultWithinDays, bool includeOverdue = true,
        int maxResults = PlantService.DefaultMaxResults, CancellationToken cancellationToken = default);
}
