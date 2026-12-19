using Crm.Models;

namespace Crm.Services.Technicians;

public interface ITechnicianService
{
    /// <summary>Elenca i tecnici (per nome), solo attivi per impostazione predefinita, con filtro opzionale per nome della competenza.</summary>
    Task<ServiceResult<IReadOnlyList<TechnicianListItemModel>>> ListAsync(
        string? skillName = null, bool activeOnly = true, CancellationToken cancellationToken = default);

    /// <summary>Fasce libere del tecnico in un giorno, lunghe almeno <paramref name="minimumMinutes"/>.</summary>
    Task<ServiceResult<TechnicianAvailabilityModel>> GetAvailabilityAsync(
        int technicianId, DateOnly date, int minimumMinutes = TechnicianService.DefaultMinimumMinutes, CancellationToken cancellationToken = default);
}
