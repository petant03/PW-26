using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Rappresentazione di <c>Intervention</c> verso client e tool, senza relazioni di navigazione.</summary>
public class InterventionModel : BaseIdModel
{
    public int PlantId { get; set; }
    public int? ContractId { get; set; }
    public InterventionType Type { get; set; }
    public InterventionPriority Priority { get; set; }
    public InterventionStatus Status { get; set; }
    public int RequiredSkillId { get; set; }
    public int EstimatedMinutes { get; set; }
    public DateTimeOffset ExpirationDate { get; set; }
    public DateTimeOffset? ScheduledStart { get; set; }
    public DateTimeOffset? ScheduledEnd { get; set; }
    public int? TechnicianId { get; set; }
    public string Description { get; set; } = string.Empty;
}
