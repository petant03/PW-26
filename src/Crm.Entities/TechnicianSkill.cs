namespace Crm.Entities;

/// <summary>Associazione molti-a-molti tra tecnico e competenza; coppia (<c>TechnicianId</c>, <c>SkillId</c>) univoca.</summary>
public class TechnicianSkill : BaseIdEntity
{
    public int TechnicianId { get; set; }
    public Technician Technician { get; set; } = null!;
    public int SkillId { get; set; }
    public Skill Skill { get; set; } = null!;
}
