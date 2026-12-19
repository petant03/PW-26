using Microsoft.EntityFrameworkCore;

namespace Crm.Data.Seeding;

public static class SyntheticDataSeeder
{
    public const int DefaultSeed = 42;

    /// <summary>
    /// Popola un database vuoto con i dati sintetici. <paramref name="referenceNow"/> è l'"oggi" della simulazione
    /// (coerente con il <see cref="TimeProvider"/> del contesto), così ogni scadenza è relativa a quella data.
    /// </summary>
    public static async Task SeedAsync(
        CrmDbContext context, DateTimeOffset referenceNow, int seed = DefaultSeed, CancellationToken cancellationToken = default)
    {
        if (await context.Customers.AnyAsync(cancellationToken))
            throw new InvalidOperationException("The database already contains data; synthetic data is only seeded into an empty database.");

        var data = SyntheticDataGenerator.Generate(referenceNow, seed);
        context.AddRange(data.Skills);
        context.AddRange(data.Customers);
        context.AddRange(data.Contracts);
        context.AddRange(data.Technicians);
        context.AddRange(data.Interventions);
        context.AddRange(data.Practices);
        await context.SaveChangesAsync(cancellationToken);
    }
}
