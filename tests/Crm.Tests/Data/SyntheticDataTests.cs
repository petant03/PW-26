using Crm.Data.Seeding;
using Crm.Entities;
using Crm.Shared;
using Crm.Shared.Enums;
using Crm.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Crm.Tests.Data;

public class SyntheticDataTests
{
    private static readonly DateTimeOffset Now = TestDatabase.ReferenceNow;

    private static SyntheticDataSet Generate(int seed = SyntheticDataSeeder.DefaultSeed) =>
        SyntheticDataGenerator.Generate(Now, seed);

    [Fact]
    public void Generate_ProducesExpectedVolumes()
    {
        var data = Generate();

        Assert.Equal(2, data.Skills.Count);
        Assert.Equal(40, data.Customers.Count);
        Assert.Equal(60, data.Sites.Count());
        Assert.Equal(100, data.Plants.Count());
        Assert.Equal(25, data.Contracts.Count);
        Assert.Equal(8, data.Technicians.Count);
        Assert.Equal(150, data.Interventions.Count);
        Assert.Equal(30, data.Practices.Count);
    }

    [Fact]
    public void Generate_SameSeed_IsIdentical()
    {
        Assert.Equal(Fingerprint(Generate(7)), Fingerprint(Generate(7)));
        Assert.NotEqual(Fingerprint(Generate(7)), Fingerprint(Generate(8)));
    }

    [Fact]
    public void Scheduled_Interventions_RespectBusinessRules()
    {
        var data = Generate();
        var scheduled = data.Interventions.Where(i => i.Technician is not null).ToList();

        foreach (var i in scheduled)
        {
            var technician = i.Technician!;
            var range = new DateRange(i.ScheduledStart!.Value, i.ScheduledEnd!.Value);

            Assert.Contains(technician.Skills, s => s.Skill == i.RequiredSkill);                        // rule 2
            Assert.True(range.End <= i.ExpirationDate);                                                 // rule 4
            Assert.All(technician.Absences, a => Assert.False(range.Overlaps(new DateRange(a.From, a.To))));   // rule 3
            Assert.True(TimeOnly.FromDateTime(range.Start.UtcDateTime) >= technician.WorkStart);        // rule 3
            Assert.True(TimeOnly.FromDateTime(range.End.UtcDateTime) <= technician.WorkEnd);
            Assert.Equal(range.Start.Date, range.End.Date);
            Assert.NotEqual(DayOfWeek.Saturday, range.Start.DayOfWeek);
            Assert.NotEqual(DayOfWeek.Sunday, range.Start.DayOfWeek);
        }

        foreach (var group in scheduled.GroupBy(i => i.Technician))                                     // rule 1
        {
            var ranges = group.Select(i => new DateRange(i.ScheduledStart!.Value, i.ScheduledEnd!.Value)).ToList();
            for (var a = 0; a < ranges.Count; a++)
                for (var b = a + 1; b < ranges.Count; b++)
                    Assert.False(ranges[a].Overlaps(ranges[b]), $"{group.Key!.FullName} has overlapping interventions");
        }
    }

    [Fact]
    public void Intervention_StatusIsConsistentWithAssignment()
    {
        foreach (var i in Generate().Interventions)
        {
            var assigned = i.Status is InterventionStatus.Planned or InterventionStatus.InProgress or InterventionStatus.Completed;
            Assert.Equal(assigned, i.Technician is not null);
            Assert.Equal(assigned, i.ScheduledStart is not null);
            if (i.Status == InterventionStatus.Completed) Assert.True(i.ScheduledEnd < Now);
            if (i.Status == InterventionStatus.Planned) Assert.True(i.ScheduledStart > Now);
            if (i.Status == InterventionStatus.InProgress) Assert.True(i.ScheduledStart <= Now);
        }
    }

    [Fact]
    public void OpenInterventions_AreNeverOnInactiveContracts()
    {
        var open = Generate().Interventions
            .Where(i => i.Status is InterventionStatus.Requested or InterventionStatus.Planned or InterventionStatus.InProgress);
        Assert.All(open, i => Assert.True(i.Contract is null || i.Contract.Status == ContractStatus.Active));
    }

    [Fact]
    public void Dataset_ContainsTheSituationsNeededByTheScenarios()
    {
        var data = Generate();
        var today = DateOnly.FromDateTime(Now.UtcDateTime);

        Assert.True(data.Contracts.Count(c => c.Status == ContractStatus.Active && c.EndDate >= today && c.EndDate <= today.AddDays(30)) >= 4);
        Assert.True(data.Contracts.Count(c => c.Status == ContractStatus.Expired) >= 3);
        Assert.All(data.Contracts, c => Assert.True(c.Plants.Count > 0 || data.Plants.Any(p => p.Contract == c)));

        var urgentThisWeek = data.Interventions.Count(i =>
            i.Status == InterventionStatus.Requested && i.Priority == InterventionPriority.Urgent && i.ExpirationDate <= Now.AddDays(7));
        Assert.True(urgentThisWeek >= 5);

        Assert.True(data.Plants.Count(p => p.NextCheckDue >= today && p.NextCheckDue <= today.AddDays(30)) >= 10);

        Assert.Contains(data.Technicians, t => t.Skills.Count == 1 && t.Skills.First().Skill.Name == "Idraulica");   // plumber only
        Assert.Contains(data.Technicians, t => t.Skills.Count == 1 && t.Skills.First().Skill.Name == "Elettrica");   // electrician only
        Assert.Contains(data.Technicians, t => t.Skills.Count == 2);
        Assert.Contains(data.Technicians, t => !t.IsActive);

        Assert.Contains(data.Practices, p => p.Status == PracticeStatus.Open && p.ExpirationDate <= Now.AddDays(7));
    }

    [Fact]
    public void NoRealLookingContactData()
    {
        var data = Generate();
        Assert.All(data.Customers, c => Assert.EndsWith(".example.com", c.Email));
        Assert.All(data.Customers, c => Assert.StartsWith("+39 000 ", c.Phone));
    }

    [Fact]
    public async Task SeedAsync_SavesEverything_AndRefusesANonEmptyDatabase()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();

        await SyntheticDataSeeder.SeedAsync(context, Now);

        Assert.Equal(40, await context.Customers.CountAsync());
        Assert.Equal(60, await context.Sites.CountAsync());
        Assert.Equal(100, await context.Plants.CountAsync());
        Assert.Equal(150, await context.Interventions.CountAsync());
        Assert.Equal(25, await context.Contracts.CountAsync());
        Assert.Equal(8, await context.Technicians.CountAsync());
        Assert.Equal(10, await context.TechnicianSkills.CountAsync());
        Assert.Equal(6, await context.TechnicianAbsences.CountAsync());
        Assert.Equal(20, await context.InterventionNotes.CountAsync());
        Assert.Equal(30, await context.Practices.CountAsync());
        Assert.All(await context.Customers.ToListAsync(), c => Assert.Equal(Now, c.CreatedUtc));

        await Assert.ThrowsAsync<InvalidOperationException>(() => SyntheticDataSeeder.SeedAsync(context, Now));
    }

    [Fact]
    public async Task SeedAsync_IsReproducible()
    {
        async Task<List<string>> SeededDescriptions()
        {
            using var db = new TestDatabase();
            await using var context = db.CreateContext();
            await SyntheticDataSeeder.SeedAsync(context, Now);
            return await context.Interventions.OrderBy(i => i.Id).Select(i => i.Description + "|" + i.TechnicianId).ToListAsync();
        }

        Assert.Equal(await SeededDescriptions(), await SeededDescriptions());
    }

    private static string Fingerprint(SyntheticDataSet data) =>
        string.Join(";", data.Customers.Select(c => c.Name))
        + string.Join(";", data.Interventions.Select(i => $"{i.Description}|{i.Status}|{i.ScheduledStart:O}|{i.Technician?.FullName}|{i.ExpirationDate:O}"));
}
