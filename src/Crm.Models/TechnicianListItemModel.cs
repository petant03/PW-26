namespace Crm.Models;

/// <summary>Tecnico con le competenze, in forma compatta per i tool: niente campi di audit.</summary>
public class TechnicianListItemModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public TimeOnly WorkStart { get; set; }
    public TimeOnly WorkEnd { get; set; }
    public bool IsActive { get; set; }
    public List<string> Skills { get; set; } = [];
}
