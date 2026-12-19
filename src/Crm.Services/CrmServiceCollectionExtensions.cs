using Crm.Data;
using Crm.Services.Contracts;
using Crm.Services.Customers;
using Crm.Services.Database;
using Crm.Services.Interventions;
using Crm.Services.Plants;
using Crm.Services.Practices;
using Crm.Services.Technicians;
using Microsoft.Extensions.DependencyInjection;

namespace Crm.Services;

public static class CrmServiceCollectionExtensions
{
    /// <summary>
    /// Registra database, mapping e service. È l'unico punto di ingresso per gli host,
    /// che così non devono referenziare <c>Crm.Data</c>, <c>Crm.Entities</c> né <c>Crm.Mapping</c>.
    /// </summary>
    public static IServiceCollection AddCrmServices(this IServiceCollection services, string connectionString)
    {
        services.AddCrmData(connectionString);
        services.AddScoped<ICrmDatabaseInitializer, CrmDatabaseInitializer>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IContractService, ContractService>();
        services.AddScoped<ITechnicianService, TechnicianService>();
        services.AddScoped<IInterventionService, InterventionService>();
        services.AddScoped<IPlantService, PlantService>();
        services.AddScoped<IPracticeService, PracticeService>();
        return services;
    }
}
