using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Intervento con i nomi utili a leggerlo, in forma compatta per i tool: niente campi di audit.</summary>
public class InterventionListItemModel
{
    public int Id { get; set; }
    public string Customer { get; set; } = string.Empty;
    public string Site { get; set; } = string.Empty;
    public int PlantId { get; set; }
    public string Plant { get; set; } = string.Empty;
    public InterventionType Type { get; set; }
    public InterventionPriority Priority { get; set; }
    public InterventionStatus Status { get; set; }
    public string RequiredSkill { get; set; } = string.Empty;
    public int EstimatedMinutes { get; set; }
    public DateTimeOffset ExpirationDate { get; set; }
    public DateTimeOffset? ScheduledStart { get; set; }
    public DateTimeOffset? ScheduledEnd { get; set; }
    public int? TechnicianId { get; set; }
    public string? Technician { get; set; }
    public string Description { get; set; } = string.Empty;
}
