using Crm.Shared;

namespace Crm.Services.Technicians;

public static class FreeSlotCalculator
{
    /// <summary>Tratti di <paramref name="workday"/> non coperti da <paramref name="busy"/>, lunghi almeno <paramref name="minimumDuration"/>.</summary>
    public static IReadOnlyList<DateRange> Compute(DateRange workday, IEnumerable<DateRange> busy, TimeSpan minimumDuration)
    {
        var free = new List<DateRange>();
        var cursor = workday.Start;

        foreach (var range in busy.Where(b => b.Overlaps(workday)).OrderBy(b => b.Start))
        {
            if (range.Start > cursor) AddIfLongEnough(cursor, range.Start);
            if (range.End > cursor) cursor = range.End;
        }
        if (cursor < workday.End) AddIfLongEnough(cursor, workday.End);
        return free;

        void AddIfLongEnough(DateTimeOffset start, DateTimeOffset end)
        {
            if (end - start >= minimumDuration) free.Add(new DateRange(start, end));
        }
    }
}
