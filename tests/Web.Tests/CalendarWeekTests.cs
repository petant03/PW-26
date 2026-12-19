using Crm.Models;
using Crm.Shared.Enums;
using Web.App.Calendar;

namespace Web.Tests;

public class CalendarWeekTests
{
    private static readonly DateOnly Monday = new(2026, 10, 26);

    private static TechnicianListItemModel Tech(int id, string name) => new() { Id = id, FullName = name };

    private static InterventionListItemModel Item(int id, int? techId, string start, string? technician = null) => new()
    {
        Id = id,
        TechnicianId = techId,
        Technician = technician,
        Status = InterventionStatus.Planned,
        ScheduledStart = start is null ? null : DateTimeOffset.Parse(start)
    };

    [Theory]
    [InlineData("2026-10-23", "2026-10-19")] // Friday
    [InlineData("2026-10-26", "2026-10-26")] // Monday
    [InlineData("2026-11-01", "2026-10-26")] // Sunday
    public void WeekStartsOnMonday(string date, string expected) =>
        Assert.Equal(DateOnly.Parse(expected), CalendarWeek.StartOfWeek(DateOnly.Parse(date)));

    [Fact]
    public void Interventions_LandInTheRightCell_InStartOrder()
    {
        var week = CalendarWeek.Build(
            Monday,
            [Tech(2, "Bianchi"), Tech(1, "Aldo")],
            [Item(10, 1, "2026-10-27T14:00:00Z"), Item(11, 1, "2026-10-27T09:00:00Z"), Item(12, 2, "2026-10-26T08:00:00Z")]);

        Assert.Equal(["Aldo", "Bianchi"], week.Rows.Select(r => r.Name));
        Assert.Equal([11, 10], week.Rows[0].Days[1].Select(i => i.Id));
        Assert.Equal([12], week.Rows[1].Days[0].Select(i => i.Id));
        Assert.Empty(week.Rows[0].Days[0]);
    }

    [Fact]
    public void UnassignedAndOutOfWeekInterventions_AreNotShown()
    {
        var week = CalendarWeek.Build(Monday, [Tech(1, "Aldo")], [Item(1, null, "2026-10-27T09:00:00Z"), Item(2, 1, "2026-11-03T09:00:00Z")]);

        Assert.All(week.Rows[0].Days, day => Assert.Empty(day));
    }

    [Fact]
    public void TechnicianMissingFromTheList_StillGetsARow()
    {
        var week = CalendarWeek.Build(Monday, [Tech(1, "Aldo")], [Item(5, 9, "2026-10-28T10:00:00Z", "Ex Collega")]);

        Assert.Equal(["Aldo", "Ex Collega"], week.Rows.Select(r => r.Name));
        Assert.Equal([5], week.Rows[1].Days[2].Select(i => i.Id));
    }

    [Fact]
    public void WeekHasSevenDaysFromItsStart()
    {
        var week = CalendarWeek.Build(Monday, [], []);

        Assert.Equal(7, week.Days.Count);
        Assert.Equal(Monday.AddDays(6), week.Days[^1]);
    }
}
