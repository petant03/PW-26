using Crm.Data;
using Crm.Entities;
using Crm.Models;
using Crm.Services.Contracts;
using Crm.Services.Interventions;
using Crm.Services.Technicians;
using Crm.Shared.Enums;
using Crm.Tests.Support;

namespace Crm.Tests.Services;

public class ContractServiceTests
{
    private static readonly DateOnly Today = new(2026, 10, 23);   // TestDatabase.ReferenceNow

    private sealed class Fixture : IDisposable
    {
        public TestDatabase Db { get; } = new();
        public int ExpiringId { get; }      // active, ends in 10 days, has a plant
        public int LongId { get; }          // active, ends in 100 days
        public int ExpiredId { get; }       // marked Expired, ended 30 days ago, has a plant
        public int StaleId { get; }         // marked Active but ended 5 days ago
        public int CancelledId { get; }     // cancelled, would end in 50 days
        public int ExpiredPlantId { get; }
        public int ExpiringPlantId { get; }
        public int CustomerId { get; }

        public Fixture()
        {
            using var context = Db.CreateContext();
            var customer = new Customer { Name = "Altavia Meccanica S.r.l." };
            var other = new Customer { Name = "Condominio Aurora" };
            var site = new Site { Customer = customer, Address = "Via del Lavoro 5", City = "Modena" };
            context.AddRange(new Skill { Name = "Elettrica" }, new Skill { Name = "Idraulica" });

            Contract Make(Customer c, int endInDays, ContractStatus status) => new()
            {
                Customer = c,
                Type = ContractType.Ordinary,
                Status = status,
                StartDate = Today.AddDays(endInDays - 365),
                EndDate = Today.AddDays(endInDays),
                ResponseSlaHours = 24,
                AnnualFee = 1200m
            };
            var expiring = Make(customer, 10, ContractStatus.Active);
            var longer = Make(other, 100, ContractStatus.Active);
            var expired = Make(customer, -30, ContractStatus.Expired);
            var stale = Make(other, -5, ContractStatus.Active);
            var cancelled = Make(other, 50, ContractStatus.Cancelled);
            var expiringPlant = new Plant { Site = site, Contract = expiring, Type = PlantType.Electrical, Description = "Quadro" };
            var expiredPlant = new Plant { Site = site, Contract = expired, Type = PlantType.Plumbing, Description = "Caldaia" };
            context.AddRange(customer, other, site, expiring, longer, expired, stale, cancelled, expiringPlant, expiredPlant);
            context.SaveChanges();

            (ExpiringId, LongId, ExpiredId, StaleId, CancelledId) = (expiring.Id, longer.Id, expired.Id, stale.Id, cancelled.Id);
            (ExpiringPlantId, ExpiredPlantId, CustomerId) = (expiringPlant.Id, expiredPlant.Id, customer.Id);
        }

        public ContractService Contracts(CrmDbContext context) => new(context, Db.Time);

        public InterventionService Interventions(CrmDbContext context) => new(context, new TechnicianService(context), Db.Time);

        public void Dispose() => Db.Dispose();
    }

    // ---------- ListAsync ----------

    [Fact]
    public async Task List_AllContracts_OrderedByEndDate_WithEffectiveStatus()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await f.Contracts(context).ListAsync(new ContractFilter());

        Assert.Equal(5, result.Value.TotalCount);
        Assert.Equal([f.ExpiredId, f.StaleId, f.ExpiringId, f.CancelledId, f.LongId], result.Value.Items.Select(c => c.Id));
        var stale = result.Value.Items.Single(c => c.Id == f.StaleId);
        Assert.Equal(ContractStatus.Expired, stale.Status);
        Assert.Equal(-5, stale.DaysToExpiry);
        Assert.Equal(10, result.Value.Items.Single(c => c.Id == f.ExpiringId).DaysToExpiry);
        Assert.Equal(1, result.Value.Items.Single(c => c.Id == f.ExpiringId).PlantCount);
    }

    [Fact]
    public async Task List_FilterByEffectiveStatus()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Contracts(context);

        Assert.Equal([f.ExpiringId, f.LongId], (await service.ListAsync(new() { Status = ContractStatus.Active })).Value.Items.Select(c => c.Id));
        Assert.Equal([f.ExpiredId, f.StaleId], (await service.ListAsync(new() { Status = ContractStatus.Expired })).Value.Items.Select(c => c.Id));
        Assert.Equal([f.CancelledId], (await service.ListAsync(new() { Status = ContractStatus.Cancelled })).Value.Items.Select(c => c.Id));
    }

    [Fact]
    public async Task List_ExpiringWithinDays_OnlyActiveContractsEndingInTheWindow()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Contracts(context);

        Assert.Equal([f.ExpiringId], (await service.ListAsync(new() { ExpiringWithinDays = 30 })).Value.Items.Select(c => c.Id));
        Assert.Equal([f.ExpiringId], (await service.ListAsync(new() { ExpiringWithinDays = 10 })).Value.Items.Select(c => c.Id));   // boundary included
        Assert.Empty((await service.ListAsync(new() { ExpiringWithinDays = 9 })).Value.Items);
        Assert.Equal([f.ExpiringId, f.LongId], (await service.ListAsync(new() { ExpiringWithinDays = 120 })).Value.Items.Select(c => c.Id));
    }

    [Fact]
    public async Task List_FilterByCustomer()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await f.Contracts(context).ListAsync(new() { CustomerId = f.CustomerId });

        Assert.Equal([f.ExpiredId, f.ExpiringId], result.Value.Items.Select(c => c.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public async Task List_InvalidExpiringWindow_IsValidationError(int days)
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        Assert.Equal(ErrorCode.ValidationError, (await f.Contracts(context).ListAsync(new() { ExpiringWithinDays = days })).Error!.Code);
    }

    [Fact]
    public async Task List_ExpiringWithinDays_ConflictsWithNonActiveStatus()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await f.Contracts(context).ListAsync(new() { ExpiringWithinDays = 30, Status = ContractStatus.Expired });

        Assert.Equal(ErrorCode.ValidationError, result.Error!.Code);
    }

    [Fact]
    public async Task List_LimitsItemsButReportsTheTotal()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await f.Contracts(context).ListAsync(new ContractFilter(), maxResults: 2);

        Assert.Equal(5, result.Value.TotalCount);
        Assert.Equal(2, result.Value.Items.Count);
    }

    // ---------- GetAsync ----------

    [Fact]
    public async Task Get_ReturnsPlantsAndOpenInterventionCount()
    {
        using var f = new Fixture();
        await using (var setup = f.Db.CreateContext())
        {
            var skill = setup.Skills.First();
            setup.Interventions.AddRange(
                NewIntervention(f.ExpiringPlantId, f.ExpiringId, skill.Id, InterventionStatus.Requested),
                NewIntervention(f.ExpiringPlantId, f.ExpiringId, skill.Id, InterventionStatus.Planned),
                NewIntervention(f.ExpiringPlantId, f.ExpiringId, skill.Id, InterventionStatus.Completed));
            setup.SaveChanges();
        }
        await using var context = f.Db.CreateContext();

        var result = await f.Contracts(context).GetAsync(f.ExpiringId);

        Assert.Equal("Altavia Meccanica S.r.l.", result.Value.Customer);
        Assert.Equal(2, result.Value.OpenInterventionCount);
        var plant = Assert.Single(result.Value.Plants);
        Assert.Equal("Via del Lavoro 5, Modena", plant.Site);
        Assert.Equal(ErrorCode.NotFound, (await f.Contracts(context).GetAsync(999)).Error!.Code);
    }

    // ---------- RenewAsync ----------

    [Fact]
    public async Task Renew_ValidContract_ExtendsFromItsEndDate()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await f.Contracts(context).RenewAsync(f.ExpiringId);

        Assert.Equal(Today.AddDays(10).AddMonths(12), result.Value.EndDate);
        Assert.Equal(Today.AddDays(10 - 365), result.Value.StartDate);
        Assert.Equal(ContractStatus.Active, result.Value.Status);
    }

    [Theory]
    [InlineData(true)]    // marked Expired
    [InlineData(false)]   // marked Active but ended
    public async Task Renew_ExpiredContract_RestartsFromToday(bool markedExpired)
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await f.Contracts(context).RenewAsync(markedExpired ? f.ExpiredId : f.StaleId, months: 6);

        Assert.Equal(Today, result.Value.StartDate);
        Assert.Equal(Today.AddMonths(6), result.Value.EndDate);
        Assert.Equal(ContractStatus.Active, result.Value.Status);
        await using var fresh = f.Db.CreateContext();
        Assert.Equal(ContractStatus.Active, fresh.Contracts.Single(c => c.Id == (markedExpired ? f.ExpiredId : f.StaleId)).Status);
    }

    [Fact]
    public async Task Renew_CanUpdateTheFee_AndRejectsInvalidOnes()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Contracts(context);

        Assert.Equal(1500m, (await service.RenewAsync(f.ExpiringId, annualFee: 1500m)).Value.AnnualFee);
        Assert.Equal(ErrorCode.ValidationError, (await service.RenewAsync(f.LongId, annualFee: 0m)).Error!.Code);
        Assert.Equal(ErrorCode.ValidationError, (await service.RenewAsync(f.LongId, annualFee: 2_000_000m)).Error!.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(37)]
    public async Task Renew_InvalidMonths_IsValidationError(int months)
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        Assert.Equal(ErrorCode.ValidationError, (await f.Contracts(context).RenewAsync(f.ExpiringId, months)).Error!.Code);
    }

    [Fact]
    public async Task Renew_CancelledOrMissing_IsRejected()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Contracts(context);

        Assert.Equal(ErrorCode.InvalidStatusTransition, (await service.RenewAsync(f.CancelledId)).Error!.Code);
        Assert.Equal(ErrorCode.NotFound, (await service.RenewAsync(999)).Error!.Code);
    }

    [Fact]
    public async Task Renew_RepeatedRenewals_StopAtTheFiveYearHorizon()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Contracts(context);

        var first = await service.RenewAsync(f.LongId, months: 36);     // ends in ~3.3 years
        var second = await service.RenewAsync(f.LongId, months: 36);    // would be ~6.3 years

        Assert.True(first.IsSuccess);
        Assert.Equal(ErrorCode.ValidationError, second.Error!.Code);
        Assert.Equal(first.Value.EndDate, (await service.GetAsync(f.LongId)).Value.EndDate);
    }

    // ---------- rule 5 ----------

    private static CreateInterventionRequest Request(int plantId) => new()
    {
        PlantId = plantId,
        Type = InterventionType.Fault,
        Priority = InterventionPriority.High,
        EstimatedMinutes = 60,
        ExpirationDate = TestDatabase.ReferenceNow.AddDays(7),
        Description = "Guasto"
    };

    [Fact]
    public async Task Rule5_CreateOnAnExpiredContract_IsRejected_UntilAdministrationRenews()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var rejected = await f.Interventions(context).CreateAsync(Request(f.ExpiredPlantId));
        await f.Contracts(context).RenewAsync(f.ExpiredId);
        var accepted = await f.Interventions(context).CreateAsync(Request(f.ExpiredPlantId));

        Assert.Equal(ErrorCode.ContractExpired, rejected.Error!.Code);
        Assert.Contains("Administration must renew", rejected.Error.Message);
        Assert.Contains("Altavia Meccanica", rejected.Error.Message);
        Assert.True(accepted.IsSuccess);
        await using var fresh = f.Db.CreateContext();
        Assert.Equal(f.ExpiredId, fresh.Interventions.Single(i => i.Id == accepted.Value.Id).ContractId);
    }

    [Fact]
    public async Task Rule5_ContractStillMarkedActiveButPastItsEnd_CountsAsExpired()
    {
        using var f = new Fixture();
        await using (var setup = f.Db.CreateContext())
        {
            var plant = setup.Plants.Single(p => p.Id == f.ExpiringPlantId);
            plant.ContractId = f.StaleId;
            setup.SaveChanges();
        }
        await using var context = f.Db.CreateContext();

        var result = await f.Interventions(context).CreateAsync(Request(f.ExpiringPlantId));

        Assert.Equal(ErrorCode.ContractExpired, result.Error!.Code);
    }

    [Fact]
    public async Task Rule5_CancelledContract_IsRejected_ValidOrMissingContractIsFine()
    {
        using var f = new Fixture();
        int plantWithoutContract, cancelledPlantId;
        await using (var setup = f.Db.CreateContext())
        {
            var site = setup.Sites.First();
            var cancelledPlant = new Plant { SiteId = site.Id, ContractId = f.CancelledId, Type = PlantType.Electrical, Description = "A" };
            var freePlant = new Plant { SiteId = site.Id, Type = PlantType.Electrical, Description = "B" };
            setup.AddRange(cancelledPlant, freePlant);
            setup.SaveChanges();
            (plantWithoutContract, cancelledPlantId) = (freePlant.Id, cancelledPlant.Id);
        }
        await using var context = f.Db.CreateContext();
        var service = f.Interventions(context);

        var cancelled = await service.CreateAsync(Request(cancelledPlantId));
        var valid = await service.CreateAsync(Request(f.ExpiringPlantId));
        var none = await service.CreateAsync(Request(plantWithoutContract));

        Assert.Equal(ErrorCode.ContractExpired, cancelled.Error!.Code);
        Assert.Contains("cancelled", cancelled.Error.Message);
        Assert.True(valid.IsSuccess);
        Assert.True(none.IsSuccess);
    }

    private static Intervention NewIntervention(int plantId, int contractId, int skillId, InterventionStatus status) => new()
    {
        PlantId = plantId,
        ContractId = contractId,
        RequiredSkillId = skillId,
        Status = status,
        Type = InterventionType.Scheduled,
        Priority = InterventionPriority.Normal,
        EstimatedMinutes = 60,
        ExpirationDate = TestDatabase.ReferenceNow.AddDays(30),
        Description = "Prova"
    };
}
