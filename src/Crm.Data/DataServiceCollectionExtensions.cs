using Crm.Data.Auditing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crm.Data;

public static class DataServiceCollectionExtensions
{
    /// <summary>Registra <see cref="CrmDbContext"/> su SQLite e l'interceptor di audit. Se manca, usa l'orologio di sistema.</summary>
    public static IServiceCollection AddCrmData(this IServiceCollection services, string connectionString)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditInterceptor>();
        services.AddDbContext<CrmDbContext>((sp, options) => options
            .UseSqlite(connectionString)
            .AddInterceptors(sp.GetRequiredService<AuditInterceptor>()));
        return services;
    }
}
