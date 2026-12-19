namespace Crm.Services.Database;

/// <summary>Prepara il database di business per gli host, che non vedono <c>Crm.Data</c>.</summary>
public interface ICrmDatabaseInitializer
{
    /// <summary>Crea il file se manca e applica le migrazioni.</summary>
    Task MigrateAsync(CancellationToken cancellationToken = default);

    /// <summary>Inserisce i dati sintetici solo se il database è vuoto; restituisce se ha inserito qualcosa.</summary>
    Task<bool> SeedSyntheticDataIfEmptyAsync(
        DateTimeOffset referenceNow, int seed = CrmDatabaseInitializer.DefaultSeed, CancellationToken cancellationToken = default);
}
