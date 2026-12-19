using Crm.Entities;
using Crm.Models;
using Crm.Services;
using Crm.Services.Customers;
using Crm.Shared.Enums;
using Crm.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Crm.Tests.Services;

public class CustomerServiceTests
{
    private static TestDatabase DatabaseWith(params string[] names)
    {
        var db = new TestDatabase();
        using var context = db.CreateContext();
        context.Customers.AddRange(names.Select(n => new Customer { Name = n, Type = CustomerType.Company }));
        context.SaveChanges();
        return db;
    }

    [Fact]
    public async Task Search_IsCaseInsensitiveAndMatchesFragments_OrderedByName()
    {
        using var db = DatabaseWith("Zeta Costruzioni", "Altavia Meccanica", "Condominio Alta Quota", "Beta Servizi");
        await using var context = db.CreateContext();

        var result = await new CustomerService(context).SearchAsync("ALTA");

        Assert.True(result.IsSuccess);
        Assert.Equal(["Altavia Meccanica", "Condominio Alta Quota"], result.Value.Select(c => c.Name));
    }

    [Fact]
    public async Task Search_NoMatch_IsSuccessWithEmptyList()
    {
        using var db = DatabaseWith("Altavia Meccanica");
        await using var context = db.CreateContext();

        var result = await new CustomerService(context).SearchAsync("inesistente");

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a")]
    public async Task Search_TooShort_IsValidationError(string query)
    {
        using var db = DatabaseWith("Altavia");
        await using var context = db.CreateContext();

        var result = await new CustomerService(context).SearchAsync(query);

        Assert.Equal(ErrorCode.ValidationError, result.Error!.Code);
    }

    [Theory]
    [InlineData("%%")]
    [InlineData("__")]
    [InlineData("\\\\")]
    public async Task Search_WildcardCharacters_AreTreatedAsLiteralText(string query)
    {
        using var db = DatabaseWith("Altavia", "Beta");
        await using var context = db.CreateContext();

        var result = await new CustomerService(context).SearchAsync(query);

        Assert.Empty(result.Value);
    }

    [Fact]
    public async Task Search_RespectsAndClampsMaxResults()
    {
        using var db = DatabaseWith(Enumerable.Range(1, 60).Select(i => $"Cliente {i:D2}").ToArray());
        await using var context = db.CreateContext();
        var service = new CustomerService(context);

        Assert.Equal(5, (await service.SearchAsync("Cliente", 5)).Value.Count);
        Assert.Equal(CustomerService.MaxResultsLimit, (await service.SearchAsync("Cliente", 1000)).Value.Count);
        Assert.Single((await service.SearchAsync("Cliente", -3)).Value);
    }

    [Fact]
    public async Task Get_ExistingAndMissing()
    {
        using var db = DatabaseWith("Altavia");
        await using var context = db.CreateContext();
        var service = new CustomerService(context);

        var found = await service.GetAsync(1);
        var missing = await service.GetAsync(999);

        Assert.Equal("Altavia", found.Value.Name);
        Assert.Equal(ErrorCode.NotFound, missing.Error!.Code);
    }

    [Fact]
    public void AddCrmServices_RegistersResolvableServices()
    {
        var services = new ServiceCollection();
        services.AddCrmServices("Data Source=:memory:");
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        using var scope = provider.CreateScope();
        Assert.IsType<CustomerService>(scope.ServiceProvider.GetRequiredService<ICustomerService>());
        Assert.IsType<Crm.Services.Interventions.InterventionService>(scope.ServiceProvider.GetRequiredService<Crm.Services.Interventions.IInterventionService>());
        Assert.IsType<Crm.Services.Contracts.ContractService>(scope.ServiceProvider.GetRequiredService<Crm.Services.Contracts.IContractService>());
        Assert.IsType<Crm.Services.Practices.PracticeService>(scope.ServiceProvider.GetRequiredService<Crm.Services.Practices.IPracticeService>());
        Assert.IsType<Crm.Services.Technicians.TechnicianService>(scope.ServiceProvider.GetRequiredService<Crm.Services.Technicians.ITechnicianService>());
    }
}
