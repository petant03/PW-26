namespace Crm.Models;

/// <summary>Rappresentazione di <c>Technician</c> verso client e tool, senza relazioni di navigazione.</summary>
public class TechnicianModel : BaseIdModel
{
    public string FullName { get; set; } = string.Empty;
    public TimeOnly WorkStart { get; set; }
    public TimeOnly WorkEnd { get; set; }
    public bool IsActive { get; set; }
}
