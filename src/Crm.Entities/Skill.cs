namespace Crm.Entities;

/// <summary>Competenza richiesta da un intervento e posseduta dai tecnici (elettrica, idraulica, ...).</summary>
public class Skill : BaseIdEntity
{
    public string Name { get; set; } = string.Empty;

    public ICollection<TechnicianSkill> Technicians { get; set; } = [];
}
