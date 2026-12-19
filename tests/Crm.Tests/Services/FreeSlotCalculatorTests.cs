using Crm.Services.Technicians;
using Crm.Shared;

namespace Crm.Tests.Services;

public class FreeSlotCalculatorTests
{
    private static readonly DateTimeOffset Day = new(2026, 10, 26, 0, 0, 0, TimeSpan.Zero);

    private static DateRange Range(double startHour, double endHour) =>
        new(Day.AddHours(startHour), Day.AddHours(endHour));

    private static readonly DateRange Workday = Range(8, 17);
    private static readonly TimeSpan Minimum = TimeSpan.FromMinutes(30);

    [Fact]
    public void NoBusy_WholeWorkdayIsFree() =>
        Assert.Equal([Workday], FreeSlotCalculator.Compute(Workday, [], Minimum));

    [Fact]
    public void BusyInTheMiddle_SplitsTheDay() =>
        Assert.Equal([Range(8, 10), Range(11, 17)], FreeSlotCalculator.Compute(Workday, [Range(10, 11)], Minimum));

    [Fact]
    public void OverlappingAndUnsortedBusy_AreMerged() =>
        Assert.Equal([Range(8, 9), Range(13, 17)],
            FreeSlotCalculator.Compute(Workday, [Range(11, 13), Range(9, 12), Range(10, 11)], Minimum));

    [Fact]
    public void BusyBeyondTheWorkday_IsClipped() =>
        Assert.Equal([Range(9, 16)], FreeSlotCalculator.Compute(Workday, [Range(6, 9), Range(16, 20)], Minimum));

    [Fact]
    public void BusyOutsideTheWorkday_IsIgnored() =>
        Assert.Equal([Workday], FreeSlotCalculator.Compute(Workday, [Range(18, 19), Range(5, 7)], Minimum));

    [Fact]
    public void FullyBusy_NothingFree() =>
        Assert.Empty(FreeSlotCalculator.Compute(Workday, [Range(7, 18)], Minimum));

    [Fact]
    public void GapShorterThanMinimum_IsDropped()
    {
        // 10:00-10:15 is a 15-minute gap, below the 30-minute minimum
        var free = FreeSlotCalculator.Compute(Workday, [Range(8, 10), Range(10.25, 17)], Minimum);
        Assert.Empty(free);
    }

    [Fact]
    public void GapEqualToMinimum_IsKept()
    {
        var free = FreeSlotCalculator.Compute(Workday, [Range(8, 10), Range(10.5, 17)], Minimum);
        Assert.Equal([Range(10, 10.5)], free);
    }

    [Fact]
    public void AdjacentBusyRanges_LeaveNoGap() =>
        Assert.Equal([Range(8, 9), Range(12, 17)], FreeSlotCalculator.Compute(Workday, [Range(9, 10), Range(10, 12)], Minimum));
}
