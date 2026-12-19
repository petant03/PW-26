using Crm.Entities;
using Crm.Shared.Enums;
using Crm.Tests.Support;

namespace Crm.Tests.Data;

public class AuditInterceptorTests
{
    [Fact]
    public void Insert_StampsCreatedAndUpdatedWithProviderTime()
    {
        using var db = new TestDatabase();
        using var context = db.CreateContext();

        var skill = new Skill { Name = "Electrical" };
        context.Skills.Add(skill);
        context.SaveChanges();

        Assert.Equal(TestDatabase.ReferenceNow, skill.CreatedUtc);
        Assert.Equal(TestDatabase.ReferenceNow, skill.UpdatedUtc);
    }

    [Fact]
    public void Update_ChangesOnlyUpdatedUtc()
    {
        using var db = new TestDatabase();
        using var context = db.CreateContext();
        var customer = new Customer { Name = "Alfa", Type = CustomerType.Company };
        context.Customers.Add(customer);
        context.SaveChanges();

        db.Time.Advance(TimeSpan.FromDays(2));
        customer.Name = "Alfa Srl";
        context.SaveChanges();

        Assert.Equal(TestDatabase.ReferenceNow, customer.CreatedUtc);
        Assert.Equal(TestDatabase.ReferenceNow.AddDays(2), customer.UpdatedUtc);
    }

    [Fact]
    public async Task InsertAsync_AlsoStamps()
    {
        using var db = new TestDatabase();
        await using var context = db.CreateContext();

        var skill = new Skill { Name = "Plumbing" };
        context.Skills.Add(skill);
        await context.SaveChangesAsync();

        Assert.Equal(TestDatabase.ReferenceNow, skill.CreatedUtc);
    }

    [Fact]
    public void ModifiedCreatedUtc_IsIgnored()
    {
        using var db = new TestDatabase();
        using var context = db.CreateContext();
        var skill = new Skill { Name = "Gas" };
        context.Skills.Add(skill);
        context.SaveChanges();

        db.Time.Advance(TimeSpan.FromHours(1));
        skill.CreatedUtc = TestDatabase.ReferenceNow.AddYears(-5);
        skill.Name = "Gas systems";
        context.SaveChanges();

        using var fresh = db.CreateContext();
        Assert.Equal(TestDatabase.ReferenceNow, fresh.Skills.Single().CreatedUtc);
    }
}
