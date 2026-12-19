using Crm.Entities;
using Crm.Models;
using Crm.Services.Technicians;
using Crm.Shared.Enums;
using Crm.Tests.Support;

namespace Crm.Tests.Services;

public class TechnicianServiceTests
{
    private static readonly DateOnly Monday = new(2026, 10, 26);
    private static readonly DateOnly Saturday = new(2026, 10, 24);

    private static DateTimeOffset At(DateOnly day, int hour, int minute = 0) =>
        new(day.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.Zero);

    /// <summary>Elettricista 08-17 attivo, idraulico attivo, elettricista inattivo.</summary>
    private sealed class Fixture : IDisposable
    {
        public TestDatabase Db { get; } = new();
        public int ElectricianId { get; }
        public int PlumberId { get; }
        public int InactiveId { get; }
        private readonly int _plantId;
        private readonly int _skillId;

        public Fixture()
        {
            using var context = Db.CreateContext();
            var electrical = new Skill { Name = "Elettrica" };
            var plumbing = new Skill { Name = "Idraulica" };
            var electrician = new Technician { FullName = "Bruno Elettri", WorkStart = new(8, 0), WorkEnd = new(17, 0), IsActive = true };
            var plumber = new Technician { FullName = "Aldo Idrauli", WorkStart = new(8, 0), WorkEnd = new(17, 0), IsActive = true };
            var inactive = new Technician { FullName = "Carlo Fermo", WorkStart = new(8, 0), WorkEnd = new(17, 0), IsActive = false };
            electrician.Skills.Add(new TechnicianSkill { Technician = electrician, Skill = electrical });
            plumber.Skills.Add(new TechnicianSkill { Technician = plumber, Skill = plumbing });
            inactive.Skills.Add(new TechnicianSkill { Technician = inactive, Skill = electrical });
            var customer = new Customer { Name = "Cliente Test" };
            var site = new Site { Customer = customer, Address = "Via Test 1", City = "Bologna" };
            var plant = new Plant { Site = site, Type = PlantType.Electrical, Description = "Quadro" };
            context.AddRange(electrician, plumber, inactive, customer, site, plant);
            context.SaveChanges();
            ElectricianId = electrician.Id;
            PlumberId = plumber.Id;
            InactiveId = inactive.Id;
            _plantId = plant.Id;
            _skillId = electrical.Id;
        }

        public void AddIntervention(DateTimeOffset start, DateTimeOffset end, InterventionStatus status = InterventionStatus.Planned)
        {
            using var context = Db.CreateContext();
            context.Interventions.Add(new Intervention
            {
                PlantId = _plantId,
                RequiredSkillId = _skillId,
                TechnicianId = ElectricianId,
                Status = status,
                ScheduledStart = start,
                ScheduledEnd = end,
                ExpirationDate = end.AddDays(10),
                EstimatedMinutes = (int)(end - start).TotalMinutes
            });
            context.SaveChanges();
        }

        public void AddAbsence(DateTimeOffset from, DateTimeOffset to)
        {
            using var context = Db.CreateContext();
            context.TechnicianAbsences.Add(new TechnicianAbsence { TechnicianId = ElectricianId, From = from, To = to, Reason = "Ferie" });
            context.SaveChanges();
        }

        public void Dispose() => Db.Dispose();
    }

    // ---------- ListAsync ----------

    [Fact]
    public async Task List_DefaultsToActiveTechniciansWithSkills_OrderedByName()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new TechnicianService(context).ListAsync();

        Assert.Equal(["Aldo Idrauli", "Bruno Elettri"], result.Value.Select(t => t.FullName));
        Assert.Equal(["Elettrica"], result.Value[1].Skills);
    }

    [Fact]
    public async Task List_IncludeInactive()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new TechnicianService(context).ListAsync(activeOnly: false);

        Assert.Equal(3, result.Value.Count);
    }

    [Theory]
    [InlineData("Elettrica")]
    [InlineData("  elettrica ")]
    public async Task List_FilterBySkill_IsCaseInsensitive(string skill)
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new TechnicianService(context).ListAsync(skill);

        Assert.Equal(["Bruno Elettri"], result.Value.Select(t => t.FullName));
    }

    [Fact]
    public async Task List_UnknownSkill_ExplainsWhichOnesExist()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new TechnicianService(context).ListAsync("Gas");

        Assert.Equal(ErrorCode.ValidationError, result.Error!.Code);
        Assert.Contains("Elettrica, Idraulica", result.Error.Message);
    }

    // ---------- GetAvailabilityAsync ----------

    [Fact]
    public async Task Availability_EmptyDay_IsWholeWorkday()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new TechnicianService(context).GetAvailabilityAsync(f.ElectricianId, Monday);

        var slot = Assert.Single(result.Value.FreeSlots);
        Assert.Equal(At(Monday, 8), slot.Start);
        Assert.Equal(At(Monday, 17), slot.End);
        Assert.Equal(UnavailabilityReason.None, result.Value.UnavailabilityReason);
    }

    [Fact]
    public async Task Availability_SubtractsPlannedAndInProgressInterventions_IgnoresCancelled()
    {
        using var f = new Fixture();
        f.AddIntervention(At(Monday, 9), At(Monday, 11));
        f.AddIntervention(At(Monday, 13), At(Monday, 14), InterventionStatus.InProgress);
        f.AddIntervention(At(Monday, 15), At(Monday, 16), InterventionStatus.Cancelled);
        await using var context = f.Db.CreateContext();

        var result = await new TechnicianService(context).GetAvailabilityAsync(f.ElectricianId, Monday);

        Assert.Equal(
            [(At(Monday, 8), At(Monday, 9)), (At(Monday, 11), At(Monday, 13)), (At(Monday, 14), At(Monday, 17))],
            result.Value.FreeSlots.Select(s => (s.Start, s.End)));
    }

    [Fact]
    public async Task Availability_MinimumMinutes_DropsShortSlots()
    {
        using var f = new Fixture();
        f.AddIntervention(At(Monday, 9), At(Monday, 16));   // leaves 08-09 and 16-17, one hour each
        await using var context = f.Db.CreateContext();
        var service = new TechnicianService(context);

        var withDefault = await service.GetAvailabilityAsync(f.ElectricianId, Monday);
        var needing90 = await service.GetAvailabilityAsync(f.ElectricianId, Monday, minimumMinutes: 90);

        Assert.Equal(2, withDefault.Value.FreeSlots.Count);
        Assert.Empty(needing90.Value.FreeSlots);
    }
    [Fact]
    public async Task Availability_PartialAbsence_LeavesTheRestOfTheDay()
    {
        using var f = new Fixture();
        f.AddAbsence(At(Monday, 12), At(Monday.AddDays(3), 0));
        await using var context = f.Db.CreateContext();

        var result = await new TechnicianService(context).GetAvailabilityAsync(f.ElectricianId, Monday);

        var slot = Assert.Single(result.Value.FreeSlots);
        Assert.Equal((At(Monday, 8), At(Monday, 12)), (slot.Start, slot.End));
        Assert.Equal(UnavailabilityReason.None, result.Value.UnavailabilityReason);
    }

    [Fact]
    public async Task Availability_FullDayAbsence_ReportsAbsence()
    {
        using var f = new Fixture();
        f.AddAbsence(At(Monday, 0), At(Monday.AddDays(2), 0));
        await using var context = f.Db.CreateContext();

        var result = await new TechnicianService(context).GetAvailabilityAsync(f.ElectricianId, Monday);

        Assert.Empty(result.Value.FreeSlots);
        Assert.Equal(UnavailabilityReason.Absence, result.Value.UnavailabilityReason);
    }

    [Fact]
    public async Task Availability_Weekend_AndInactive_HaveReasons()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();
        var service = new TechnicianService(context);

        var weekend = await service.GetAvailabilityAsync(f.ElectricianId, Saturday);
        var inactive = await service.GetAvailabilityAsync(f.InactiveId, Monday);

        Assert.Equal(UnavailabilityReason.Weekend, weekend.Value.UnavailabilityReason);
        Assert.Equal(UnavailabilityReason.Inactive, inactive.Value.UnavailabilityReason);
        Assert.Empty(weekend.Value.FreeSlots);
        Assert.Empty(inactive.Value.FreeSlots);
    }

    [Fact]
    public async Task Availability_UnknownTechnician_IsNotFound()
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new TechnicianService(context).GetAvailabilityAsync(999, Monday);

        Assert.Equal(ErrorCode.NotFound, result.Error!.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(14)]
    [InlineData(481)]
    public async Task Availability_InvalidMinimumMinutes_IsValidationError(int minutes)
    {
        using var f = new Fixture();
        await using var context = f.Db.CreateContext();

        var result = await new TechnicianService(context).GetAvailabilityAsync(f.ElectricianId, Monday, minutes);

        Assert.Equal(ErrorCode.ValidationError, result.Error!.Code);
    }
}
