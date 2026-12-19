using Crm.Models;

namespace Web.App.Calendar;

/// <summary>Una riga del calendario: un tecnico e, per ciascun giorno della settimana, i suoi interventi in ordine di inizio.</summary>
public sealed record TechnicianRow(int TechnicianId, string Name, IReadOnlyList<IReadOnlyList<InterventionListItemModel>> Days);

/// <summary>Settimana (da lunedì) di interventi organizzata per tecnico e giorno. Giorni e orari sono in UTC, come nei tool.</summary>
public sealed record CalendarWeek(DateOnly Start, IReadOnlyList<DateOnly> Days, IReadOnlyList<TechnicianRow> Rows)
{
    public static DateOnly StartOfWeek(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    public static CalendarWeek Build(
        DateOnly weekStart, IEnumerable<TechnicianListItemModel> technicians, IEnumerable<InterventionListItemModel> interventions)
    {
        var days = Enumerable.Range(0, 7).Select(weekStart.AddDays).ToList();
        var scheduled = interventions.Where(i => i is { TechnicianId: not null, ScheduledStart: not null }).ToList();

        // A technician who no longer appears in the list (inactive) still gets a row if the week holds work for them
        var people = technicians.ToDictionary(t => t.Id, t => t.FullName);
        foreach (var i in scheduled.Where(i => !people.ContainsKey(i.TechnicianId!.Value)))
            people[i.TechnicianId!.Value] = i.Technician ?? $"Tecnico {i.TechnicianId}";

        var rows = people
            .OrderBy(p => p.Value, StringComparer.CurrentCulture)
            .Select(p => new TechnicianRow(
                p.Key, p.Value,
                days.Select(day => (IReadOnlyList<InterventionListItemModel>)scheduled
                        .Where(i => i.TechnicianId == p.Key && DateOnly.FromDateTime(i.ScheduledStart!.Value.UtcDateTime) == day)
                        .OrderBy(i => i.ScheduledStart)
                        .ToList())
                    .ToList()))
            .ToList();

        return new CalendarWeek(weekStart, days, rows);
    }
}
