using Crm.Entities;
using Crm.Models;
using Crm.Services.Plants;
using Crm.Shared.Enums;
using Crm.Tests.Support;

namespace Crm.Tests.Services;

public class PlantServiceTests
{
    private static readonly DateOnly Today = new(2026, 10, 23);

    private sealed class Fixture : IDisposable
    {
        public TestDatabase Db { get; } = new();
        public int OverdueId { get; }
        public int SoonId { get; }
        public int LaterId { get; }
        public int NoCheckId { get; }

        public Fixture()
        {
            using var context = Db.CreateContext();
            var skill = new Skill { Name = "Elettrica" };
            var customer = new Customer { Name = "Altavia Meccanica S.r.l." };
            var site = new Site { Customer = customer, Address = "Via del Lavoro 5", City = "Modena" };
            Plant Make(int? dueInDays, string description) => new()
            {
                Site = site,
                Type = PlantType.Electrical,
                Description = description,
                NextCheckDue = dueInDays is { } d ? Today.AddDays(d) : null,
                LastCheckDate = dueInDays is { } d2 ? Today.AddDays(d2 - 365) : null
            };
            var overdue = Make(-10, "Quadro scaduto");
            var soon = Make(12, "Gruppo di continuità");
            var later = Make(90, "Impianto di terra");
            var none = Make(null, "Senza verifica");
            context.AddRange(skill, customer, site, overdue, soon, later, none);
            context.SaveChanges();
            context.Interventions.AddRange(
                NewIntervention(soon.Id, skill.Id, InterventionStatus.Planned),
                NewIntervention(soon.Id, skill.Id, InterventionStatus.Requested),
                NewIntervention(soon.Id, skill.Id, InterventionStatus.Completed));
            context.SaveChanges();
            (OverdueId, SoonId, LaterId, NoCheckId) = (overdue.Id, soon.Id, later.Id, none.Id);
        }

        private static Intervention NewIntervention(int plantId, int skillId, InterventionStatus status) => new()
        {
            PlantId = plantId, RequiredSkillId = skillId, Status = status, Type = InterventionType.Inspection,
            Priority = InterventionPriority.Normal, EstimatedMinutes = 60,
            ExpirationDate = TestDatabase.ReferenceNow.AddDays(30), Description = "Verifica"
        };

        public void Dispose() => Db.Dispose();
    }

    [Fact]
    public async Task ListExpiringChecks_OverdueFirst_ExcludesLaterAndUnchecked()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new PlantService(context, f.Db.Time).ListExpiringChecksAsync();

        Assert.Equal(2, result.Value.TotalCount);
        Assert.Equal([f.OverdueId, f.SoonId], result.Value.Items.Select(i => i.PlantId));
        var overdue = result.Value.Items[0];
        Assert.True(overdue.IsOverdue);
        Assert.Equal(-10, overdue.DaysToDue);
        Assert.Equal("Altavia Meccanica S.r.l.", overdue.Customer);
        Assert.Equal("Via del Lavoro 5, Modena", overdue.Site);
        Assert.False(result.Value.Items[1].IsOverdue);
        Assert.Equal(12, result.Value.Items[1].DaysToDue);
    }

    [Fact]
    public async Task ListExpiringChecks_WindowAndOverdueSwitch()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = new PlantService(context, f.Db.Time);

        Assert.Equal([f.SoonId], (await service.ListExpiringChecksAsync(includeOverdue: false)).Value.Items.Select(i => i.PlantId));
        Assert.Equal([f.OverdueId], (await service.ListExpiringChecksAsync(withinDays: 11)).Value.Items.Select(i => i.PlantId));
        Assert.Equal(3, (await service.ListExpiringChecksAsync(withinDays: 90)).Value.TotalCount);
    }

    [Fact]
    public async Task ListExpiringChecks_CountsOnlyOpenInterventions()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new PlantService(context, f.Db.Time).ListExpiringChecksAsync();

        Assert.Equal(0, result.Value.Items.Single(i => i.PlantId == f.OverdueId).OpenInterventionCount);
        Assert.Equal(2, result.Value.Items.Single(i => i.PlantId == f.SoonId).OpenInterventionCount);   // Planned + Requested, not Completed
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public async Task ListExpiringChecks_InvalidWindow_IsValidationError(int days)
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new PlantService(context, f.Db.Time).ListExpiringChecksAsync(days);

        Assert.Equal(ErrorCode.ValidationError, result.Error!.Code);
    }

    [Fact]
    public async Task ListExpiringChecks_LimitsItemsButReportsTheTotal()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new PlantService(context, f.Db.Time).ListExpiringChecksAsync(withinDays: 90, maxResults: 1);

        Assert.Equal(3, result.Value.TotalCount);
        Assert.Single(result.Value.Items);
    }
}
