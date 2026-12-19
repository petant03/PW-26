using Crm.Data;
using Crm.Data.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Crm.Services.Database;

public class CrmDatabaseInitializer(CrmDbContext context) : ICrmDatabaseInitializer
{
    public const int DefaultSeed = SyntheticDataSeeder.DefaultSeed;

    public Task MigrateAsync(CancellationToken cancellationToken = default) =>
        context.Database.MigrateAsync(cancellationToken);

    public async Task<bool> SeedSyntheticDataIfEmptyAsync(
        DateTimeOffset referenceNow, int seed = DefaultSeed, CancellationToken cancellationToken = default)
    {
        if (await context.Customers.AnyAsync(cancellationToken)) return false;
        await SyntheticDataSeeder.SeedAsync(context, referenceNow, seed, cancellationToken);
        return true;
    }
}
