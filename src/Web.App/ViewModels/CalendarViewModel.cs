using Crm.Models;
using Crm.Services.Interventions;
using Crm.Services.Technicians;
using Microsoft.Extensions.Options;
using Web.App.Calendar;
using Web.App.Settings;

namespace Web.App.ViewModels;

/// <summary>Stato del calendario: settimana mostrata, interventi letti dai service (sola lettura) e da assegnare.</summary>
public sealed class CalendarViewModel(IInterventionService interventions, ITechnicianService technicians, IOptions<AgentSettings> settings)
{
    public const int UnassignedToShow = 10;

    public DateOnly WeekStart { get; private set; } = CalendarWeek.StartOfWeek(DateOnly.FromDateTime(settings.Value.SimulatedNow.UtcDateTime));

    public CalendarWeek? Week { get; private set; }

    /// <summary>Interventi senza tecnico, per scadenza crescente (i primi <see cref="UnassignedToShow"/>).</summary>
    public IReadOnlyList<InterventionListItemModel> Unassigned { get; private set; } = [];

    public int UnassignedTotal { get; private set; }

    /// <summary>Gli interventi della settimana superano il massimo restituibile dal service: il calendario è incompleto.</summary>
    public bool IsTruncated { get; private set; }

    public string? Error { get; private set; }

    public DateOnly Today => DateOnly.FromDateTime(settings.Value.SimulatedNow.UtcDateTime);

    public Task PreviousWeekAsync(CancellationToken cancellationToken = default) => MoveAsync(-7, cancellationToken);

    public Task NextWeekAsync(CancellationToken cancellationToken = default) => MoveAsync(7, cancellationToken);

    public Task ThisWeekAsync(CancellationToken cancellationToken = default)
    {
        WeekStart = CalendarWeek.StartOfWeek(Today);
        return LoadAsync(cancellationToken);
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        Error = null;
        var from = new DateTimeOffset(WeekStart.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);

        ServiceResult<IReadOnlyList<TechnicianListItemModel>> staff;
        ServiceResult<InterventionListModel> week, open;
        try
        {
            staff = await technicians.ListAsync(cancellationToken: cancellationToken);
            week = await interventions.ListAsync(
                new InterventionFilter { ScheduledFrom = from, ScheduledTo = from.AddDays(7) }, InterventionServiceLimit, cancellationToken);
            open = await interventions.ListAsync(new InterventionFilter { UnassignedOnly = true }, UnassignedToShow, cancellationToken);
        }
        catch (Exception ex) when (ex is Microsoft.Data.Sqlite.SqliteException or Microsoft.EntityFrameworkCore.DbUpdateException)
        {
            // Typically the MCP server has not created the database yet
            Error = $"database del CRM non leggibile ({ex.Message})";
            Week = null;
            return;
        }

        if (!staff.IsSuccess || !week.IsSuccess || !open.IsSuccess)
        {
            Error = (staff.Error ?? week.Error ?? open.Error)!.Message;
            Week = null;
            return;
        }

        Week = CalendarWeek.Build(WeekStart, staff.Value, week.Value.Items);
        IsTruncated = week.Value.TotalCount > week.Value.Items.Count;
        Unassigned = open.Value.Items;
        UnassignedTotal = open.Value.TotalCount;
    }

    private Task MoveAsync(int days, CancellationToken cancellationToken)
    {
        WeekStart = WeekStart.AddDays(days);
        return LoadAsync(cancellationToken);
    }

    private const int InterventionServiceLimit = InterventionService.MaxResultsLimit;
}
