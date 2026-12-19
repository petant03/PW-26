using Crm.Data;
using Crm.Entities;
using Crm.Models;
using Crm.Services.Interventions;
using Crm.Services.Technicians;
using Crm.Shared.Enums;
using Crm.Tests.Support;
using Microsoft.EntityFrameworkCore;

namespace Crm.Tests.Services;

public class InterventionServiceTests
{
    // "Now" is Friday 2026-10-23 08:00 UTC (TestDatabase.ReferenceNow)
    private static readonly DateOnly Monday = new(2026, 10, 26);
    private static readonly DateOnly Tuesday = new(2026, 10, 27);
    private static readonly DateOnly Saturday = new(2026, 10, 24);

    private static DateTimeOffset At(DateOnly day, int hour, int minute = 0) =>
        new(day.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.Zero);

    private sealed class Fixture : IDisposable
    {
        public TestDatabase Db { get; } = new();
        public int ElectricianId { get; }
        public int SecondElectricianId { get; }
        public int PlumberId { get; }
        public int InactiveId { get; }
        public int ElectricalPlantId { get; }
        public int PlumbingPlantId { get; }
        private readonly int _electricalSkillId;
        private readonly int _plumbingSkillId;

        public Fixture()
        {
            using var context = Db.CreateContext();
            var electrical = new Skill { Name = "Elettrica" };
            var plumbing = new Skill { Name = "Idraulica" };
            Technician Tech(string name, Skill skill, bool active = true)
            {
                var t = new Technician { FullName = name, WorkStart = new(8, 0), WorkEnd = new(17, 0), IsActive = active };
                t.Skills.Add(new TechnicianSkill { Technician = t, Skill = skill });
                return t;
            }
            var electrician = Tech("Bruno Elettri", electrical);
            var second = Tech("Diego Voltini", electrical);
            var plumber = Tech("Aldo Idrauli", plumbing);
            var inactive = Tech("Carlo Fermo", electrical, active: false);
            var customer = new Customer { Name = "Cliente Test" };
            var site = new Site { Customer = customer, Address = "Via Test 1", City = "Bologna" };
            var electricalPlant = new Plant { Site = site, Type = PlantType.Electrical, Description = "Quadro generale" };
            var plumbingPlant = new Plant { Site = site, Type = PlantType.Plumbing, Description = "Caldaia" };
            context.AddRange(electrician, second, plumber, inactive, customer, site, electricalPlant, plumbingPlant);
            context.SaveChanges();
            (ElectricianId, SecondElectricianId, PlumberId, InactiveId) = (electrician.Id, second.Id, plumber.Id, inactive.Id);
            (ElectricalPlantId, PlumbingPlantId) = (electricalPlant.Id, plumbingPlant.Id);
            (_electricalSkillId, _plumbingSkillId) = (electrical.Id, plumbing.Id);
        }

        public InterventionService Service(CrmDbContext context) => new(context, new TechnicianService(context), Db.Time);

        public CrmDbContext Context() => Db.CreateContext();

        public int Add(
            InterventionStatus status = InterventionStatus.Requested, int minutes = 60, int expiresInDays = 10,
            InterventionPriority priority = InterventionPriority.Normal, bool plumbing = false,
            int? technicianId = null, DateTimeOffset? start = null, DateTimeOffset? expiration = null)
        {
            using var context = Db.CreateContext();
            var intervention = new Intervention
            {
                PlantId = plumbing ? PlumbingPlantId : ElectricalPlantId,
                RequiredSkillId = plumbing ? _plumbingSkillId : _electricalSkillId,
                Status = status,
                Priority = priority,
                Type = InterventionType.Fault,
                EstimatedMinutes = minutes,
                ExpirationDate = expiration ?? TestDatabase.ReferenceNow.AddDays(expiresInDays),
                TechnicianId = technicianId,
                ScheduledStart = start,
                ScheduledEnd = start?.AddMinutes(minutes),
                Description = "Intervento di prova"
            };
            context.Interventions.Add(intervention);
            context.SaveChanges();
            return intervention.Id;
        }

        public void AddAbsence(int technicianId, DateTimeOffset from, DateTimeOffset to)
        {
            using var context = Db.CreateContext();
            context.TechnicianAbsences.Add(new TechnicianAbsence { TechnicianId = technicianId, From = from, To = to, Reason = "Ferie" });
            context.SaveChanges();
        }

        public Intervention Reload(int id)
        {
            using var context = Db.CreateContext();
            return context.Interventions.AsNoTracking().Single(i => i.Id == id);
        }

        public void Dispose() => Db.Dispose();
    }

    // ---------- ListAsync / GetAsync ----------

    [Fact]
    public async Task List_OrdersByExpiration_AndReportsTotal()
    {
        using var f = new Fixture();
        var late = f.Add(expiresInDays: 20);
        var soon = f.Add(expiresInDays: 2);
        var middle = f.Add(expiresInDays: 9);
        await using var context = f.Context();

        var result = await f.Service(context).ListAsync(new InterventionFilter(), maxResults: 2);

        Assert.Equal(3, result.Value.TotalCount);
        Assert.Equal([soon, middle], result.Value.Items.Select(i => i.Id));
        Assert.DoesNotContain(late, result.Value.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task List_FiltersByStatusPriorityAndTechnician()
    {
        using var f = new Fixture();
        var urgentRequested = f.Add(priority: InterventionPriority.Urgent);
        f.Add(priority: InterventionPriority.Low);
        var planned = f.Add(InterventionStatus.Planned, technicianId: f.ElectricianId, start: At(Monday, 9));
        await using var context = f.Context();
        var service = f.Service(context);

        Assert.Equal([urgentRequested], (await service.ListAsync(new() { Priority = InterventionPriority.Urgent })).Value.Items.Select(i => i.Id));
        Assert.Equal([planned], (await service.ListAsync(new() { Status = InterventionStatus.Planned })).Value.Items.Select(i => i.Id));
        Assert.Equal([planned], (await service.ListAsync(new() { TechnicianId = f.ElectricianId })).Value.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task List_UnassignedOnly_ExcludesCancelledUnlessAskedExplicitly()
    {
        using var f = new Fixture();
        var requested = f.Add();
        var cancelled = f.Add(InterventionStatus.Cancelled);
        f.Add(InterventionStatus.Planned, technicianId: f.ElectricianId, start: At(Monday, 9));
        await using var context = f.Context();
        var service = f.Service(context);

        Assert.Equal([requested], (await service.ListAsync(new() { UnassignedOnly = true })).Value.Items.Select(i => i.Id));
        Assert.Equal([cancelled], (await service.ListAsync(new() { UnassignedOnly = true, Status = InterventionStatus.Cancelled })).Value.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task List_FiltersByScheduledWindowAndExpiration()
    {
        using var f = new Fixture();
        var monday = f.Add(InterventionStatus.Planned, technicianId: f.ElectricianId, start: At(Monday, 9));
        var tuesday = f.Add(InterventionStatus.Planned, technicianId: f.ElectricianId, start: At(Tuesday, 9));
        var expiring = f.Add(expiresInDays: 1);
        await using var context = f.Context();
        var service = f.Service(context);

        var mondayOnly = await service.ListAsync(new() { ScheduledFrom = At(Monday, 0), ScheduledTo = At(Tuesday, 0) });
        var expiresSoon = await service.ListAsync(new() { ExpiresBefore = TestDatabase.ReferenceNow.AddDays(2) });

        Assert.Equal([monday], mondayOnly.Value.Items.Select(i => i.Id));
        Assert.Equal([expiring], expiresSoon.Value.Items.Select(i => i.Id));
        Assert.Contains(tuesday, (await service.ListAsync(new() { ScheduledFrom = At(Tuesday, 0) })).Value.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task List_InvalidWindow_IsValidationError()
    {
        using var f = new Fixture();
        await using var context = f.Context();

        var result = await f.Service(context).ListAsync(new() { ScheduledFrom = At(Tuesday, 0), ScheduledTo = At(Monday, 0) });

        Assert.Equal(ErrorCode.ValidationError, result.Error!.Code);
    }

    [Fact]
    public async Task Get_ReturnsReadableNames_OrNotFound()
    {
        using var f = new Fixture();
        var id = f.Add(InterventionStatus.Planned, technicianId: f.ElectricianId, start: At(Monday, 9));
        await using var context = f.Context();
        var service = f.Service(context);

        var found = (await service.GetAsync(id)).Value;

        Assert.Equal("Cliente Test", found.Customer);
        Assert.Equal("Via Test 1, Bologna", found.Site);
        Assert.Equal("Bruno Elettri", found.Technician);
        Assert.Equal("Elettrica", found.RequiredSkill);
        Assert.Equal(ErrorCode.NotFound, (await service.GetAsync(999)).Error!.Code);
    }

    // ---------- CreateAsync ----------

    private static CreateInterventionRequest Request(int plantId, string description = "Guasto al quadro", int minutes = 90, int expiresInDays = 7) => new()
    {
        PlantId = plantId,
        Type = InterventionType.Fault,
        Priority = InterventionPriority.High,
        EstimatedMinutes = minutes,
        ExpirationDate = TestDatabase.ReferenceNow.AddDays(expiresInDays),
        Description = description
    };

    [Fact]
    public async Task Create_ProducesARequestedInterventionWithTheSkillOfThePlant()
    {
        using var f = new Fixture();
        await using var context = f.Context();
        var service = f.Service(context);

        var electrical = await service.CreateAsync(Request(f.ElectricalPlantId));
        var plumbing = await service.CreateAsync(Request(f.PlumbingPlantId));

        Assert.Equal(InterventionStatus.Requested, electrical.Value.Status);
        Assert.Null(electrical.Value.TechnicianId);
        Assert.Null(electrical.Value.ScheduledStart);
        Assert.Equal("Elettrica", electrical.Value.RequiredSkill);
        Assert.Equal("Idraulica", plumbing.Value.RequiredSkill);
        Assert.Equal(TestDatabase.ReferenceNow, f.Reload(electrical.Value.Id).CreatedUtc);
    }

    [Fact]
    public async Task Create_InvalidInput_IsRejected()
    {
        using var f = new Fixture();
        await using var context = f.Context();
        var service = f.Service(context);

        Assert.Equal(ErrorCode.ValidationError, (await service.CreateAsync(Request(f.ElectricalPlantId, description: "  "))).Error!.Code);
        Assert.Equal(ErrorCode.ValidationError, (await service.CreateAsync(Request(f.ElectricalPlantId, minutes: 5))).Error!.Code);
        Assert.Equal(ErrorCode.ValidationError, (await service.CreateAsync(Request(f.ElectricalPlantId, minutes: 600))).Error!.Code);
        Assert.Equal(ErrorCode.ValidationError, (await service.CreateAsync(Request(f.ElectricalPlantId, expiresInDays: -1))).Error!.Code);
        Assert.Equal(ErrorCode.NotFound, (await service.CreateAsync(Request(999))).Error!.Code);
        Assert.Equal(0, await context.Interventions.CountAsync());
    }

    // ---------- ScheduleAsync ----------

    [Fact]
    public async Task Schedule_Valid_MakesItPlannedWithComputedEnd()
    {
        using var f = new Fixture();
        var id = f.Add(minutes: 90);
        await using var context = f.Context();

        var result = await f.Service(context).ScheduleAsync(id, f.ElectricianId, At(Monday, 9));

        Assert.True(result.IsSuccess);
        Assert.Equal(InterventionStatus.Planned, result.Value.Status);
        Assert.Equal(At(Monday, 10, 30), result.Value.ScheduledEnd);
        var stored = f.Reload(id);
        Assert.Equal(f.ElectricianId, stored.TechnicianId);
        Assert.Equal(At(Monday, 9), stored.ScheduledStart);
    }

    [Theory]
    [InlineData(InterventionStatus.Planned)]
    [InlineData(InterventionStatus.InProgress)]
    [InlineData(InterventionStatus.Completed)]
    [InlineData(InterventionStatus.Cancelled)]
    public async Task Schedule_OnlyRequestedInterventions(InterventionStatus status)
    {
        using var f = new Fixture();
        var id = f.Add(status);
        await using var context = f.Context();

        var result = await f.Service(context).ScheduleAsync(id, f.ElectricianId, At(Monday, 9));

        Assert.Equal(ErrorCode.InvalidStatusTransition, result.Error!.Code);
    }

    [Fact]
    public async Task Schedule_Rule2_WrongSkill_ListsQualifiedTechnicians()
    {
        using var f = new Fixture();
        var id = f.Add();
        await using var context = f.Context();

        var result = await f.Service(context).ScheduleAsync(id, f.PlumberId, At(Monday, 9));

        Assert.Equal(ErrorCode.SkillMismatch, result.Error!.Code);
        Assert.Contains("Elettrica", result.Error.Message);
        Assert.Contains("Bruno Elettri", result.Error.Message);
        Assert.DoesNotContain("Carlo Fermo", result.Error.Message);   // inactive
        Assert.Equal(InterventionStatus.Requested, f.Reload(id).Status);
    }

    [Fact]
    public async Task Schedule_Rule4_EndingAfterExpiration_IsRejected_EndingExactlyOnItIsAllowed()
    {
        using var f = new Fixture();
        var tooLate = f.Add(minutes: 60, expiration: At(Monday, 10));
        var justInTime = f.Add(minutes: 60, expiration: At(Monday, 10));
        await using var context = f.Context();
        var service = f.Service(context);

        var rejected = await service.ScheduleAsync(tooLate, f.ElectricianId, At(Monday, 9, 30));
        var accepted = await service.ScheduleAsync(justInTime, f.ElectricianId, At(Monday, 9));

        Assert.Equal(ErrorCode.ExpirationDateExceeded, rejected.Error!.Code);
        Assert.True(accepted.IsSuccess);
    }

    [Theory]
    [InlineData(7, 0, 60)]     // starts before the work day
    [InlineData(16, 30, 60)]   // ends after the work day
    [InlineData(16, 30, 480)]  // would span two days
    public async Task Schedule_Rule3_OutsideWorkingHours_IsRejected(int hour, int minute, int minutes)
    {
        using var f = new Fixture();
        var id = f.Add(minutes: minutes, expiresInDays: 30);
        await using var context = f.Context();

        var result = await f.Service(context).ScheduleAsync(id, f.ElectricianId, At(Monday, hour, minute));

        Assert.Equal(ErrorCode.TechnicianUnavailable, result.Error!.Code);
        Assert.Contains("working hours", result.Error.Message);
    }

    [Fact]
    public async Task Schedule_Rule3_BoundariesOfTheWorkDay_AreAllowed()
    {
        using var f = new Fixture();
        var first = f.Add(minutes: 60);
        var last = f.Add(minutes: 60);
        await using var context = f.Context();
        var service = f.Service(context);

        Assert.True((await service.ScheduleAsync(first, f.ElectricianId, At(Monday, 8))).IsSuccess);
        Assert.True((await service.ScheduleAsync(last, f.ElectricianId, At(Monday, 16))).IsSuccess);
    }

    [Fact]
    public async Task Schedule_Rule3_Weekend_IsRejected()
    {
        using var f = new Fixture();
        var id = f.Add();
        await using var context = f.Context();

        var result = await f.Service(context).ScheduleAsync(id, f.ElectricianId, At(Saturday, 9));

        Assert.Equal(ErrorCode.TechnicianUnavailable, result.Error!.Code);
        Assert.Contains("weekend", result.Error.Message);
    }

    [Fact]
    public async Task Schedule_Rule3_Absence_IsRejected_WithAlternatives()
    {
        using var f = new Fixture();
        f.AddAbsence(f.ElectricianId, At(Monday, 8), At(Monday, 12));
        var id = f.Add(minutes: 60);
        await using var context = f.Context();

        var result = await f.Service(context).ScheduleAsync(id, f.ElectricianId, At(Monday, 9));

        Assert.Equal(ErrorCode.TechnicianUnavailable, result.Error!.Code);
        Assert.Contains("absent (Ferie)", result.Error.Message);
        Assert.Contains("12:00-17:00", result.Error.Message);
    }

    [Fact]
    public async Task Schedule_InactiveTechnician_IsRejected()
    {
        using var f = new Fixture();
        var id = f.Add();
        await using var context = f.Context();

        var result = await f.Service(context).ScheduleAsync(id, f.InactiveId, At(Monday, 9));

        Assert.Equal(ErrorCode.TechnicianUnavailable, result.Error!.Code);
        Assert.Contains("not active", result.Error.Message);
    }

    [Fact]
    public async Task Schedule_Rule1_Overlap_IsRejected_AdjacentAndCancelledAreFine()
    {
        using var f = new Fixture();
        var existing = f.Add(InterventionStatus.Planned, technicianId: f.ElectricianId, start: At(Monday, 9));   // 09-10
        f.Add(InterventionStatus.Cancelled, technicianId: f.ElectricianId, start: At(Monday, 13));            // ignored
        var overlapping = f.Add(minutes: 60);
        var adjacent = f.Add(minutes: 60);
        var overCancelled = f.Add(minutes: 60);
        await using var context = f.Context();
        var service = f.Service(context);

        var rejected = await service.ScheduleAsync(overlapping, f.ElectricianId, At(Monday, 9, 30));
        var next = await service.ScheduleAsync(adjacent, f.ElectricianId, At(Monday, 10));
        var cancelledSlot = await service.ScheduleAsync(overCancelled, f.ElectricianId, At(Monday, 13));

        Assert.Equal(ErrorCode.TechnicianUnavailable, rejected.Error!.Code);
        Assert.Contains($"intervention {existing}", rejected.Error.Message);
        Assert.Contains("Free slots on that day", rejected.Error.Message);
        Assert.True(next.IsSuccess);
        Assert.True(cancelledSlot.IsSuccess);
        Assert.Equal(InterventionStatus.Requested, f.Reload(overlapping).Status);
    }

    [Fact]
    public async Task Schedule_StartInThePast_IsValidationError()
    {
        using var f = new Fixture();
        var id = f.Add();
        await using var context = f.Context();

        var result = await f.Service(context).ScheduleAsync(id, f.ElectricianId, TestDatabase.ReferenceNow.AddHours(-1));

        Assert.Equal(ErrorCode.ValidationError, result.Error!.Code);
    }

    [Fact]
    public async Task Schedule_UnknownInterventionOrTechnician_IsNotFound()
    {
        using var f = new Fixture();
        var id = f.Add();
        await using var context = f.Context();
        var service = f.Service(context);

        Assert.Equal(ErrorCode.NotFound, (await service.ScheduleAsync(999, f.ElectricianId, At(Monday, 9))).Error!.Code);
        Assert.Equal(ErrorCode.NotFound, (await service.ScheduleAsync(id, 999, At(Monday, 9))).Error!.Code);
    }

    // ---------- RescheduleAsync ----------

    [Fact]
    public async Task Reschedule_MovesThePlannedIntervention_EvenOntoItsOwnPreviousSlot()
    {
        using var f = new Fixture();
        var id = f.Add(InterventionStatus.Planned, minutes: 120, technicianId: f.ElectricianId, start: At(Monday, 9));   // 09-11
        await using var context = f.Context();
        var service = f.Service(context);

        var shifted = await service.RescheduleAsync(id, At(Monday, 10));    // 10-12 overlaps its own old slot
        var otherDay = await service.RescheduleAsync(id, At(Tuesday, 14));

        Assert.True(shifted.IsSuccess);
        Assert.True(otherDay.IsSuccess);
        Assert.Equal(At(Tuesday, 16), f.Reload(id).ScheduledEnd);
        Assert.Equal(InterventionStatus.Planned, f.Reload(id).Status);
    }

    [Fact]
    public async Task Reschedule_CanChangeTechnician_AndChecksTheirSkill()
    {
        using var f = new Fixture();
        var id = f.Add(InterventionStatus.Planned, technicianId: f.ElectricianId, start: At(Monday, 9));
        await using var context = f.Context();
        var service = f.Service(context);

        var wrong = await service.RescheduleAsync(id, At(Monday, 9), f.PlumberId);
        var right = await service.RescheduleAsync(id, At(Monday, 9), f.SecondElectricianId);

        Assert.Equal(ErrorCode.SkillMismatch, wrong.Error!.Code);
        Assert.Equal(f.SecondElectricianId, right.Value.TechnicianId);
    }

    [Theory]
    [InlineData(InterventionStatus.Completed)]
    [InlineData(InterventionStatus.Cancelled)]
    [InlineData(InterventionStatus.InProgress)]
    [InlineData(InterventionStatus.Requested)]
    public async Task Reschedule_Rule6_OnlyPlannedInterventionsCanBeMoved(InterventionStatus status)
    {
        using var f = new Fixture();
        var id = f.Add(status);
        await using var context = f.Context();

        var result = await f.Service(context).RescheduleAsync(id, At(Monday, 9), f.ElectricianId);

        Assert.Equal(ErrorCode.InvalidStatusTransition, result.Error!.Code);
    }

    [Fact]
    public async Task Reschedule_BeyondExpiration_IsRejectedAndLeavesTheOldSlot()
    {
        using var f = new Fixture();
        var id = f.Add(InterventionStatus.Planned, technicianId: f.ElectricianId, start: At(Monday, 9), expiration: At(Tuesday, 12));
        await using var context = f.Context();

        var result = await f.Service(context).RescheduleAsync(id, At(Tuesday, 14));

        Assert.Equal(ErrorCode.ExpirationDateExceeded, result.Error!.Code);
        Assert.Equal(At(Monday, 9), f.Reload(id).ScheduledStart);
    }

    [Fact]
    public async Task Reschedule_OntoAnotherInterventionOfTheSameTechnician_IsRejected()
    {
        using var f = new Fixture();
        var moving = f.Add(InterventionStatus.Planned, technicianId: f.ElectricianId, start: At(Monday, 9));
        f.Add(InterventionStatus.Planned, technicianId: f.ElectricianId, start: At(Monday, 14));
        await using var context = f.Context();

        var result = await f.Service(context).RescheduleAsync(moving, At(Monday, 14));

        Assert.Equal(ErrorCode.TechnicianUnavailable, result.Error!.Code);
    }

    [Fact]
    public async Task Create_Duplicate_IsRejected_UnlessTheExistingOneIsClosedOrDiffers()
    {
        using var f = new Fixture();
        await using var context = f.Context();
        var service = f.Service(context);

        var first = await service.CreateAsync(Request(f.ElectricalPlantId));
        var again = await service.CreateAsync(Request(f.ElectricalPlantId));
        var otherText = await service.CreateAsync(Request(f.ElectricalPlantId, "Altro guasto"));
        var otherPlant = await service.CreateAsync(Request(f.PlumbingPlantId));
        await using (var setup = f.Context())
        {
            var stored = setup.Interventions.Single(i => i.Id == first.Value.Id);
            stored.Status = InterventionStatus.Completed;
            setup.SaveChanges();
        }
        var afterCompletion = await service.CreateAsync(Request(f.ElectricalPlantId));

        Assert.Equal(ErrorCode.ValidationError, again.Error!.Code);
        Assert.Contains($"id {first.Value.Id}", again.Error.Message);
        Assert.True(otherText.IsSuccess);
        Assert.True(otherPlant.IsSuccess);
        Assert.True(afterCompletion.IsSuccess);
    }
}