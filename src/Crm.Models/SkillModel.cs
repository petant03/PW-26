namespace Crm.Models;

/// <summary>Rappresentazione di <c>Skill</c> verso client e tool, senza relazioni di navigazione.</summary>
public class SkillModel : BaseIdModel
{
    public string Name { get; set; } = string.Empty;
}
