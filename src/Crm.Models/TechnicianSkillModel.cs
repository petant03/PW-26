namespace Crm.Models;

/// <summary>Rappresentazione di <c>TechnicianSkill</c> verso client e tool, senza relazioni di navigazione.</summary>
public class TechnicianSkillModel : BaseIdModel
{
    public int TechnicianId { get; set; }
    public int SkillId { get; set; }
}
