using Crm.Shared.Enums;

namespace Crm.Entities;

/// <summary>Intervento di manutenzione: cuore del sistema.</summary>
public class Intervention : BaseIdEntity
{
    public int PlantId { get; set; }
    public Plant Plant { get; set; } = null!;
    public int? ContractId { get; set; }
    public Contract? Contract { get; set; }
    public InterventionType Type { get; set; }
    public InterventionPriority Priority { get; set; }
    public InterventionStatus Status { get; set; }
    public int RequiredSkillId { get; set; }
    public Skill RequiredSkill { get; set; } = null!;
    public int EstimatedMinutes { get; set; }
    /// <summary>Termine oltre il quale l'intervento non può essere programmato né spostato.</summary>
    public DateTimeOffset ExpirationDate { get; set; }
    public DateTimeOffset? ScheduledStart { get; set; }
    public DateTimeOffset? ScheduledEnd { get; set; }
    /// <summary>Nullo finché l'intervento non è assegnato.</summary>
    public int? TechnicianId { get; set; }
    public Technician? Technician { get; set; }
    public string Description { get; set; } = string.Empty;

    public ICollection<InterventionNote> Notes { get; set; } = [];
}
