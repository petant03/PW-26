using Crm.Models;
using Crm.Shared.Enums;

namespace Crm.Services.Practices;

public interface IPracticeService
{
    /// <summary>Elenca le pratiche per scadenza crescente; <paramref name="maxResults"/> è limitato a <see cref="PracticeService.MaxResultsLimit"/>.</summary>
    Task<ServiceResult<PracticeListModel>> ListAsync(
        PracticeFilter filter, int maxResults = PracticeService.DefaultMaxResults, CancellationToken cancellationToken = default);

    Task<ServiceResult<PracticeListItemModel>> GetAsync(int practiceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Apre una pratica (stato <c>Open</c>). Rifiuta un duplicato: stesso cliente, tipo e descrizione di una pratica non chiusa,
    /// così una richiesta ripetuta per errore non crea due pratiche.
    /// </summary>
    Task<ServiceResult<PracticeListItemModel>> CreateAsync(CreatePracticeRequest request, CancellationToken cancellationToken = default);

    /// <summary>Transizioni ammesse: Open → InProgress | Closed, InProgress → Open | Closed, Closed → Open (riapertura).</summary>
    Task<ServiceResult<PracticeListItemModel>> UpdateStatusAsync(int practiceId, PracticeStatus newStatus, CancellationToken cancellationToken = default);
}
