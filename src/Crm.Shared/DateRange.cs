namespace Crm.Shared;

/// <summary>Intervallo di tempo semiaperto <c>[Start, End)</c>: due intervalli adiacenti non si sovrappongono.</summary>
public readonly record struct DateRange
{
    public DateRange(DateTimeOffset start, DateTimeOffset end)
    {
        if (end < start)
            throw new ArgumentException("End must not be earlier than Start.", nameof(end));
        Start = start;
        End = end;
    }

    public DateTimeOffset Start { get; }
    public DateTimeOffset End { get; }
    public TimeSpan Duration => End - Start;

    public bool Overlaps(DateRange other) => Start < other.End && other.Start < End;

    public bool Contains(DateTimeOffset instant) => instant >= Start && instant < End;

    public bool Contains(DateRange other) => other.Start >= Start && other.End <= End;
}
