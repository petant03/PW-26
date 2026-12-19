using Crm.Models;

namespace Crm.Services.Contracts;

public interface IContractService
{
    /// <summary>Elenca i contratti per data di fine crescente; <paramref name="maxResults"/> è limitato a <see cref="ContractService.MaxResultsLimit"/>.</summary>
    Task<ServiceResult<ContractListModel>> ListAsync(
        ContractFilter filter, int maxResults = ContractService.DefaultMaxResults, CancellationToken cancellationToken = default);

    Task<ServiceResult<ContractDetailsModel>> GetAsync(int contractId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Rinnova di <paramref name="months"/> mesi. Un contratto ancora valido si prolunga dalla data di fine;
    /// uno scaduto riparte da oggi. Un contratto annullato non si rinnova. Non idempotente: due rinnovi prolungano due volte,
    /// entro il tetto di <see cref="ContractService.MaxHorizonYears"/> anni da oggi.
    /// </summary>
    Task<ServiceResult<ContractListItemModel>> RenewAsync(
        int contractId, int months = ContractService.DefaultRenewalMonths, decimal? annualFee = null, CancellationToken cancellationToken = default);
}
