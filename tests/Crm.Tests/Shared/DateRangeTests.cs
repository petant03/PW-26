using Crm.Shared;

namespace Crm.Tests.Shared;

public class DateRangeTests
{
    private static readonly DateTimeOffset Nine = new(2026, 10, 23, 9, 0, 0, TimeSpan.Zero);

    private static DateRange Range(int startHour, int endHour) =>
        new(Nine.AddHours(startHour - 9), Nine.AddHours(endHour - 9));

    [Fact]
    public void Overlaps_PartialOverlap_ReturnsTrue() =>
        Assert.True(Range(9, 11).Overlaps(Range(10, 12)));

    [Fact]
    public void Overlaps_Contained_ReturnsTrue() =>
        Assert.True(Range(9, 17).Overlaps(Range(10, 11)));

    [Fact]
    public void Overlaps_Adjacent_ReturnsFalse() =>
        Assert.False(Range(9, 10).Overlaps(Range(10, 11)));

    [Fact]
    public void Overlaps_Disjoint_ReturnsFalse() =>
        Assert.False(Range(9, 10).Overlaps(Range(14, 15)));

    [Fact]
    public void Overlaps_IsSymmetric() =>
        Assert.Equal(Range(9, 11).Overlaps(Range(10, 12)), Range(10, 12).Overlaps(Range(9, 11)));

    [Fact]
    public void Contains_Instant_EndIsExclusive()
    {
        var r = Range(9, 10);
        Assert.True(r.Contains(Nine));
        Assert.False(r.Contains(Nine.AddHours(1)));
    }

    [Fact]
    public void Contains_Range_RequiresFullInclusion()
    {
        Assert.True(Range(8, 18).Contains(Range(9, 10)));
        Assert.False(Range(9, 10).Contains(Range(9, 11)));
    }

    [Fact]
    public void Constructor_EndBeforeStart_Throws() =>
        Assert.Throws<ArgumentException>(() => new DateRange(Nine, Nine.AddHours(-1)));

    [Fact]
    public void Duration_IsEndMinusStart() =>
        Assert.Equal(TimeSpan.FromHours(2), Range(9, 11).Duration);
}
