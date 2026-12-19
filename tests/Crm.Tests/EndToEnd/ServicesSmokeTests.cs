using Crm.Models;
using Crm.Services;
using Crm.Services.Contracts;
using Crm.Services.Customers;
using Crm.Services.Database;
using Crm.Services.Interventions;
using Crm.Services.Practices;
using Crm.Services.Technicians;
using Crm.Shared.Enums;
using Crm.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace Crm.Tests.EndToEnd;

/// <summary>
/// Percorso completo come lo vedrà un host: solo <c>AddCrmServices</c> e le interfacce dei service, su un vero file SQLite.
/// </summary>
public sealed class ServicesSmokeTests : IDisposable
{
    private static readonly DateTimeOffset Now = TestDatabase.ReferenceNow;
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "crm-smoke-" + Guid.NewGuid().ToString("N"));
    private readonly ServiceProvider _provider;

    public ServicesSmokeTests()
    {
        Directory.CreateDirectory(_directory);
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(new MutableTimeProvider(Now));
        services.AddCrmServices($"Data Source={Path.Combine(_directory, "crm.db")}");
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    private async Task<IServiceScope> PreparedScopeAsync()
    {
        var scope = _provider.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<ICrmDatabaseInitializer>();
        await initializer.MigrateAsync();
        await initializer.SeedSyntheticDataIfEmptyAsync(Now);
        return scope;
    }

    [Fact]
    public async Task Initializer_MigratesAndSeedsOnlyOnce()
    {
        using var scope = _provider.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<ICrmDatabaseInitializer>();

        await initializer.MigrateAsync();
        Assert.True(await initializer.SeedSyntheticDataIfEmptyAsync(Now));
        Assert.False(await initializer.SeedSyntheticDataIfEmptyAsync(Now));
        await initializer.MigrateAsync();   // idempotent

        Assert.True(File.Exists(Path.Combine(_directory, "crm.db")));
    }

    [Fact]
    public async Task SeededDatabase_AnswersTheQuestionsOfTheScenarios()
    {
        using var scope = await PreparedScopeAsync();
        var sp = scope.ServiceProvider;

        var customers = await sp.GetRequiredService<ICustomerService>().SearchAsync("condominio");
        var technicians = await sp.GetRequiredService<ITechnicianService>().ListAsync();
        var urgent = await sp.GetRequiredService<IInterventionService>().ListAsync(
            new() { UnassignedOnly = true, Priority = InterventionPriority.Urgent, ExpiresBefore = Now.AddDays(7) });
        var expiring = await sp.GetRequiredService<IContractService>().ListAsync(new() { ExpiringWithinDays = 30 });
        var expired = await sp.GetRequiredService<IContractService>().ListAsync(new() { Status = ContractStatus.Expired });
        var practices = await sp.GetRequiredService<IPracticeService>().ListAsync(new() { ExpiringWithinDays = 7 });

        Assert.Equal(10, customers.Value.Count);
        Assert.Equal(7, technicians.Value.Count);   // one is inactive
        Assert.True(urgent.Value.TotalCount >= 5);
        Assert.True(expiring.Value.TotalCount >= 4);
        Assert.True(expired.Value.TotalCount >= 3);
        Assert.NotEmpty(practices.Value.Items);
    }

    [Fact]
    public async Task Planner_CanScheduleAnUrgentRequest_AndTheCalendarReflectsIt()
    {
        using var scope = await PreparedScopeAsync();
        var interventions = scope.ServiceProvider.GetRequiredService<IInterventionService>();
        var technicians = scope.ServiceProvider.GetRequiredService<ITechnicianService>();
        var today = DateOnly.FromDateTime(Now.UtcDateTime);

        var urgent = (await interventions.ListAsync(new() { UnassignedOnly = true, Priority = InterventionPriority.Urgent })).Value.Items;
        InterventionListItemModel? scheduled = null;
        foreach (var item in urgent)
        {
            foreach (var technician in (await technicians.ListAsync(item.RequiredSkill)).Value)
            {
                var slots = (await technicians.GetAvailabilityAsync(technician.Id, today, item.EstimatedMinutes)).Value.FreeSlots
                    .Where(s => s.Start >= Now && s.Start.AddMinutes(item.EstimatedMinutes) <= item.ExpirationDate);
                var slot = slots.FirstOrDefault();
                if (slot is null) continue;
                var result = await interventions.ScheduleAsync(item.Id, technician.Id, slot.Start);
                Assert.True(result.IsSuccess, result.Error?.Message);
                scheduled = result.Value;
                break;
            }
            if (scheduled is not null) break;
        }

        Assert.NotNull(scheduled);
        Assert.Equal(InterventionStatus.Planned, scheduled.Status);
        var after = (await technicians.GetAvailabilityAsync(scheduled.TechnicianId!.Value, today, 15)).Value.FreeSlots;
        Assert.DoesNotContain(after, s => s.Start < scheduled.ScheduledEnd && s.End > scheduled.ScheduledStart);
    }

    [Fact]
    public async Task Rule5_OnTheSeededData_ExpiredContractBlocksCreationUntilRenewed()
    {
        using var scope = await PreparedScopeAsync();
        var contracts = scope.ServiceProvider.GetRequiredService<IContractService>();
        var interventions = scope.ServiceProvider.GetRequiredService<IInterventionService>();

        var expired = (await contracts.ListAsync(new() { Status = ContractStatus.Expired })).Value.Items[0];
        var plant = (await contracts.GetAsync(expired.Id)).Value.Plants[0];
        var request = new CreateInterventionRequest
        {
            PlantId = plant.Id, Type = InterventionType.Fault, Priority = InterventionPriority.High,
            EstimatedMinutes = 60, ExpirationDate = Now.AddDays(5), Description = "Guasto segnalato"
        };

        var blocked = await interventions.CreateAsync(request);
        await contracts.RenewAsync(expired.Id);
        var allowed = await interventions.CreateAsync(request);

        Assert.Equal(ErrorCode.ContractExpired, blocked.Error!.Code);
        Assert.True(allowed.IsSuccess);
    }

    public void Dispose()
    {
        _provider.Dispose();
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_directory, recursive: true); } catch (IOException) { }
    }
}
