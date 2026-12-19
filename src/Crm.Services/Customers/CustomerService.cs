using Crm.Data;
using Crm.Mapping;
using Crm.Models;
using Microsoft.EntityFrameworkCore;

namespace Crm.Services.Customers;

public class CustomerService(CrmDbContext context) : ICustomerService
{
    public const int MinQueryLength = 2;
    public const int DefaultMaxResults = 20;
    public const int MaxResultsLimit = 50;

    public async Task<ServiceResult<IReadOnlyList<CustomerModel>>> SearchAsync(
        string query, int maxResults = DefaultMaxResults, CancellationToken cancellationToken = default)
    {
        var text = query?.Trim() ?? string.Empty;
        if (text.Length < MinQueryLength)
            return ServiceResult<IReadOnlyList<CustomerModel>>.Fail(
                ErrorCode.ValidationError, $"The search text must have at least {MinQueryLength} characters.");

        var limit = Math.Clamp(maxResults, 1, MaxResultsLimit);
        var pattern = $"%{EscapeLike(text)}%";

        var entities = await context.Customers
            .AsNoTracking()
            .Where(c => EF.Functions.Like(c.Name, pattern, "\\"))
            .OrderBy(c => c.Name)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return ServiceResult<IReadOnlyList<CustomerModel>>.Ok(entities.Select(c => c.ToModel()).ToList());
    }

    public async Task<ServiceResult<CustomerModel>> GetAsync(int customerId, CancellationToken cancellationToken = default)
    {
        var entity = await context.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId, cancellationToken);
        return entity is null
            ? ServiceResult<CustomerModel>.Fail(ErrorCode.NotFound, $"Customer {customerId} does not exist.")
            : ServiceResult<CustomerModel>.Ok(entity.ToModel());
    }

    /// <summary>Neutralizza <c>%</c>, <c>_</c> e il carattere di escape, così il testo cercato è sempre letterale.</summary>
    private static string EscapeLike(string text) =>
        text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
