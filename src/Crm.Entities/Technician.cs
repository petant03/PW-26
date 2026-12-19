namespace Crm.Entities;

/// <summary>Tecnico con orario di lavoro e competenze.</summary>
public class Technician : BaseIdEntity
{
    public string FullName { get; set; } = string.Empty;
    public TimeOnly WorkStart { get; set; }
    public TimeOnly WorkEnd { get; set; }
    public bool IsActive { get; set; }

    public ICollection<TechnicianSkill> Skills { get; set; } = [];
    public ICollection<TechnicianAbsence> Absences { get; set; } = [];
    public ICollection<Intervention> Interventions { get; set; } = [];
}
