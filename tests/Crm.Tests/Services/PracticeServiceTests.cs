using Crm.Data;
using Crm.Entities;
using Crm.Models;
using Crm.Services.Practices;
using Crm.Shared.Enums;
using Crm.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Crm.Tests.Services;

public class PracticeServiceTests
{
    private static readonly DateTimeOffset Now = TestDatabase.ReferenceNow;

    private sealed class Fixture : IDisposable
    {
        public TestDatabase Db { get; } = new();
        public int CustomerAId { get; }
        public int CustomerBId { get; }
        public int OpenSoonId { get; }       // Open, Quote, A, expires in 3 days
        public int InProgressId { get; }     // InProgress, Complaint, A, expires in 20 days
        public int ClosedId { get; }         // Closed, Dispute, B, expired 5 days ago
        public int OverdueId { get; }        // Open, Renewal, B, expired 2 days ago

        public Fixture()
        {
            using var context = Db.CreateContext();
            var a = new Customer { Name = "Altavia Meccanica S.r.l." };
            var b = new Customer { Name = "Condominio Aurora" };
            Practice Make(Customer c, PracticeType type, PracticeStatus status, int expiresInDays, string description) => new()
            {
                Customer = c,
                Type = type,
                Status = status,
                OpenedAt = Now.AddDays(-10),
                ExpirationDate = Now.AddDays(expiresInDays),
                Description = description
            };
            var openSoon = Make(a, PracticeType.Quote, PracticeStatus.Open, 3, "Preventivo nuovo quadro");
            var inProgress = Make(a, PracticeType.Complaint, PracticeStatus.InProgress, 20, "Reclamo su intervento");
            var closed = Make(b, PracticeType.Dispute, PracticeStatus.Closed, -5, "Contestazione fattura");
            var overdue = Make(b, PracticeType.Renewal, PracticeStatus.Open, -2, "Rinnovo contratto");
            context.AddRange(a, b, openSoon, inProgress, closed, overdue);
            context.SaveChanges();
            (CustomerAId, CustomerBId) = (a.Id, b.Id);
            (OpenSoonId, InProgressId, ClosedId, OverdueId) = (openSoon.Id, inProgress.Id, closed.Id, overdue.Id);
        }

        public PracticeService Service(CrmDbContext context) => new(context, Db.Time);

        public Practice Reload(int id)
        {
            using var context = Db.CreateContext();
            return context.Practices.AsNoTracking().Single(p => p.Id == id);
        }

        public void Dispose() => Db.Dispose();
    }

    // ---------- ListAsync ----------

    [Fact]
    public async Task List_Default_ExcludesClosed_OrderedByExpiration_FlagsOverdue()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await f.Service(context).ListAsync(new PracticeFilter());

        Assert.Equal(3, result.Value.TotalCount);
        Assert.Equal([f.OverdueId, f.OpenSoonId, f.InProgressId], result.Value.Items.Select(p => p.Id));
        var overdue = result.Value.Items[0];
        Assert.True(overdue.IsOverdue);
        Assert.Equal(-2, overdue.DaysToExpiry);
        Assert.False(result.Value.Items[1].IsOverdue);
        Assert.Equal(3, result.Value.Items[1].DaysToExpiry);
    }

    [Fact]
    public async Task List_IncludeClosed_AndExplicitStatus()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Service(context);

        var all = await service.ListAsync(new() { IncludeClosed = true });
        var closedOnly = await service.ListAsync(new() { Status = PracticeStatus.Closed });

        Assert.Equal([f.ClosedId, f.OverdueId, f.OpenSoonId, f.InProgressId], all.Value.Items.Select(p => p.Id));
        Assert.Equal([f.ClosedId], closedOnly.Value.Items.Select(p => p.Id));
        Assert.False(closedOnly.Value.Items[0].IsOverdue);   // a closed practice is never overdue
    }

    [Fact]
    public async Task List_FilterByTypeAndCustomer()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Service(context);

        Assert.Equal([f.OverdueId], (await service.ListAsync(new() { Type = PracticeType.Renewal })).Value.Items.Select(p => p.Id));
        Assert.Equal([f.OpenSoonId, f.InProgressId], (await service.ListAsync(new() { CustomerId = f.CustomerAId })).Value.Items.Select(p => p.Id));
    }

    [Fact]
    public async Task List_ExpiringWithinDays_IncludesOverdueButNotClosed()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Service(context);

        Assert.Equal([f.OverdueId, f.OpenSoonId], (await service.ListAsync(new() { ExpiringWithinDays = 7 })).Value.Items.Select(p => p.Id));
        Assert.Equal([f.OverdueId, f.OpenSoonId, f.InProgressId], (await service.ListAsync(new() { ExpiringWithinDays = 30 })).Value.Items.Select(p => p.Id));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(366)]
    public async Task List_InvalidExpiringWindow_IsValidationError(int days)
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        Assert.Equal(ErrorCode.ValidationError, (await f.Service(context).ListAsync(new() { ExpiringWithinDays = days })).Error!.Code);
    }

    [Fact]
    public async Task List_LimitsItemsButReportsTheTotal()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await f.Service(context).ListAsync(new PracticeFilter(), maxResults: 1);

        Assert.Equal(3, result.Value.TotalCount);
        Assert.Single(result.Value.Items);
    }

    [Fact]
    public async Task Get_ReturnsTheCustomerName_OrNotFound()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Service(context);

        Assert.Equal("Condominio Aurora", (await service.GetAsync(f.ClosedId)).Value.Customer);
        Assert.Equal(ErrorCode.NotFound, (await service.GetAsync(999)).Error!.Code);
    }

    // ---------- CreateAsync ----------

    private static CreatePracticeRequest Request(int customerId, string description = "Preventivo impianto fotovoltaico", DateTimeOffset? expiration = null) => new()
    {
        CustomerId = customerId,
        Type = PracticeType.Quote,
        Description = description,
        ExpirationDate = expiration
    };

    [Fact]
    public async Task Create_OpensAPracticeWithDefaultDeadline()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await f.Service(context).CreateAsync(Request(f.CustomerAId));

        Assert.True(result.IsSuccess);
        Assert.Equal(PracticeStatus.Open, result.Value.Status);
        Assert.Equal(Now, result.Value.OpenedAt);
        Assert.Equal(Now.AddDays(30), result.Value.ExpirationDate);
        Assert.Equal("Altavia Meccanica S.r.l.", result.Value.Customer);
    }

    [Fact]
    public async Task Create_WithExplicitDeadline()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await f.Service(context).CreateAsync(Request(f.CustomerAId, expiration: Now.AddDays(5)));

        Assert.Equal(Now.AddDays(5), result.Value.ExpirationDate);
    }

    [Fact]
    public async Task Create_InvalidInput_IsRejectedAndSavesNothing()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Service(context);

        Assert.Equal(ErrorCode.ValidationError, (await service.CreateAsync(Request(f.CustomerAId, description: " "))).Error!.Code);
        Assert.Equal(ErrorCode.ValidationError, (await service.CreateAsync(Request(f.CustomerAId, description: new string('x', 501)))).Error!.Code);
        Assert.Equal(ErrorCode.ValidationError, (await service.CreateAsync(Request(f.CustomerAId, expiration: Now.AddDays(-1)))).Error!.Code);
        Assert.Equal(ErrorCode.ValidationError, (await service.CreateAsync(new CreatePracticeRequest { CustomerId = f.CustomerAId, Type = (PracticeType)99, Description = "x" })).Error!.Code);
        Assert.Equal(ErrorCode.NotFound, (await service.CreateAsync(Request(999))).Error!.Code);
        Assert.Equal(4, await context.Practices.CountAsync());
    }

    [Fact]
    public async Task Create_Duplicate_IsRejected_UnlessTheExistingOneIsClosedOrDiffers()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Service(context);

        var first = await service.CreateAsync(Request(f.CustomerAId));
        var again = await service.CreateAsync(Request(f.CustomerAId));
        var otherText = await service.CreateAsync(Request(f.CustomerAId, "Preventivo diverso"));
        var otherCustomer = await service.CreateAsync(Request(f.CustomerBId));
        await service.UpdateStatusAsync(first.Value.Id, PracticeStatus.Closed);
        var afterClosing = await service.CreateAsync(Request(f.CustomerAId));

        Assert.Equal(ErrorCode.ValidationError, again.Error!.Code);
        Assert.Contains($"id {first.Value.Id}", again.Error.Message);
        Assert.True(otherText.IsSuccess);
        Assert.True(otherCustomer.IsSuccess);
        Assert.True(afterClosing.IsSuccess);
    }

    // ---------- UpdateStatusAsync ----------

    [Theory]
    [InlineData(PracticeStatus.Open, PracticeStatus.InProgress)]
    [InlineData(PracticeStatus.Open, PracticeStatus.Closed)]
    [InlineData(PracticeStatus.InProgress, PracticeStatus.Open)]
    [InlineData(PracticeStatus.InProgress, PracticeStatus.Closed)]
    [InlineData(PracticeStatus.Closed, PracticeStatus.Open)]
    public async Task UpdateStatus_AllowedTransitions(PracticeStatus from, PracticeStatus to)
    {
        using var f = new Fixture();
        var id = from switch { PracticeStatus.Open => f.OpenSoonId, PracticeStatus.InProgress => f.InProgressId, _ => f.ClosedId };
        await using var context = f.Db.CreateContext();

        var result = await f.Service(context).UpdateStatusAsync(id, to);

        Assert.True(result.IsSuccess);
        Assert.Equal(to, result.Value.Status);
        Assert.Equal(to, f.Reload(id).Status);
    }

    [Fact]
    public async Task UpdateStatus_ClosedCannotJumpToInProgress_AndSameStatusIsRejected()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Service(context);

        var jump = await service.UpdateStatusAsync(f.ClosedId, PracticeStatus.InProgress);
        var same = await service.UpdateStatusAsync(f.OpenSoonId, PracticeStatus.Open);

        Assert.Equal(ErrorCode.InvalidStatusTransition, jump.Error!.Code);
        Assert.Contains("reopened", jump.Error.Message);
        Assert.Equal(ErrorCode.InvalidStatusTransition, same.Error!.Code);
        Assert.Equal(PracticeStatus.Closed, f.Reload(f.ClosedId).Status);
    }

    [Fact]
    public async Task UpdateStatus_UnknownPracticeOrStatus()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = f.Service(context);

        Assert.Equal(ErrorCode.NotFound, (await service.UpdateStatusAsync(999, PracticeStatus.Closed)).Error!.Code);
        Assert.Equal(ErrorCode.ValidationError, (await service.UpdateStatusAsync(f.OpenSoonId, (PracticeStatus)42)).Error!.Code);
    }

    [Fact]
    public async Task UpdateStatus_StampsUpdatedUtc()
    {
        using var f = new Fixture();
        f.Db.Time.Advance(TimeSpan.FromDays(1));
        await using var context = f.Db.CreateContext();

        await f.Service(context).UpdateStatusAsync(f.OpenSoonId, PracticeStatus.InProgress);

        Assert.Equal(Now, f.Reload(f.OpenSoonId).CreatedUtc);
        Assert.Equal(Now.AddDays(1), f.Reload(f.OpenSoonId).UpdatedUtc);
    }
}
