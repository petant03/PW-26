using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Filtri per l'elenco degli interventi; tutti facoltativi e combinabili.</summary>
public class InterventionFilter
{
    public InterventionStatus? Status { get; set; }
    public InterventionPriority? Priority { get; set; }

    /// <summary>Solo interventi senza tecnico; se <see cref="Status"/> è nullo esclude anche gli annullati.</summary>
    public bool UnassignedOnly { get; set; }

    public int? TechnicianId { get; set; }

    /// <summary>Interventi programmati che si sovrappongono all'intervallo <c>[ScheduledFrom, ScheduledTo)</c>.</summary>
    public DateTimeOffset? ScheduledFrom { get; set; }
    public DateTimeOffset? ScheduledTo { get; set; }

    /// <summary>Interventi con <c>ExpirationDate</c> precedente a questo istante.</summary>
    public DateTimeOffset? ExpiresBefore { get; set; }
}
