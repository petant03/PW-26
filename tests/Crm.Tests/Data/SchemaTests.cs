using Crm.Entities;
using Crm.Shared.Enums;
using Crm.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Crm.Tests.Data;

public class SchemaTests
{
    [Fact]
    public void DateTimeOffset_CanBeComparedAndOrderedInSql()
    {
        using var db = new TestDatabase();
        using var context = db.CreateContext();
        var (plant, skill) = SeedPlantAndSkill(context);
        var t0 = TestDatabase.ReferenceNow;
        foreach (var offsetHours in new[] { 5, 1, 3 })
            context.Interventions.Add(NewIntervention(plant, skill, t0.AddHours(offsetHours)));
        context.Interventions.Add(NewIntervention(plant, skill, null));
        context.SaveChanges();

        var ordered = context.Interventions
            .Where(i => i.ScheduledStart > t0.AddHours(2))
            .OrderBy(i => i.ScheduledStart)
            .Select(i => i.ScheduledStart)
            .ToList();

        Assert.Equal([t0.AddHours(3), t0.AddHours(5)], ordered);
    }

    [Fact]
    public void Enums_AreStoredAsReadableStrings()
    {
        using var db = new TestDatabase();
        using var context = db.CreateContext();
        context.Customers.Add(new Customer { Name = "Condominio Sole", Type = CustomerType.Condominium });
        context.SaveChanges();

        var raw = context.Database.SqlQuery<string>($"SELECT Type AS Value FROM Customer").Single();
        Assert.Equal("Condominium", raw);
    }

    [Fact]
    public void TechnicianSkill_PairMustBeUnique()
    {
        using var db = new TestDatabase();
        using var context = db.CreateContext();
        var technician = new Technician { FullName = "Mario Test" };
        var skill = new Skill { Name = "Electrical" };
        context.TechnicianSkills.Add(new TechnicianSkill { Technician = technician, Skill = skill });
        context.SaveChanges();

        context.TechnicianSkills.Add(new TechnicianSkill { TechnicianId = technician.Id, SkillId = skill.Id });
        Assert.Throws<DbUpdateException>(() => context.SaveChanges());
    }

    [Fact]
    public void Customer_WithSites_CannotBeDeleted()
    {
        using var db = new TestDatabase();
        using var context = db.CreateContext();
        var customer = new Customer { Name = "Beta", Sites = [new Site { Address = "Via Roma 1", City = "Bologna" }] };
        context.Customers.Add(customer);
        context.SaveChanges();

        using var fresh = db.CreateContext();
        fresh.Customers.Remove(fresh.Customers.Single());
        Assert.Throws<DbUpdateException>(() => fresh.SaveChanges());
    }

    private static (Plant, Skill) SeedPlantAndSkill(Crm.Data.CrmDbContext context)
    {
        var customer = new Customer { Name = "Gamma" };
        var site = new Site { Customer = customer, Address = "Via Po 2", City = "Modena" };
        var plant = new Plant { Site = site, Type = PlantType.Electrical, Description = "Panel" };
        var skill = new Skill { Name = "Electrical" };
        context.AddRange(customer, site, plant, skill);
        context.SaveChanges();
        return (plant, skill);
    }

    private static Intervention NewIntervention(Plant plant, Skill skill, DateTimeOffset? start) => new()
    {
        PlantId = plant.Id,
        RequiredSkillId = skill.Id,
        Type = InterventionType.Fault,
        Priority = InterventionPriority.Urgent,
        Status = InterventionStatus.Requested,
        EstimatedMinutes = 60,
        ExpirationDate = TestDatabase.ReferenceNow.AddDays(7),
        ScheduledStart = start
    };
}
