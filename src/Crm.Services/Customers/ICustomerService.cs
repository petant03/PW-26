using Crm.Models;

namespace Crm.Services.Customers;

public interface ICustomerService
{
    /// <summary>Cerca per frammento del nome, senza distinguere maiuscole e minuscole; ordina per nome.</summary>
    Task<ServiceResult<IReadOnlyList<CustomerModel>>> SearchAsync(string query, int maxResults = CustomerService.DefaultMaxResults, CancellationToken cancellationToken = default);

    Task<ServiceResult<CustomerModel>> GetAsync(int customerId, CancellationToken cancellationToken = default);
}
