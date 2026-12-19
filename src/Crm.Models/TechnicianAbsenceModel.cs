namespace Crm.Models;

/// <summary>Rappresentazione di <c>TechnicianAbsence</c> verso client e tool, senza relazioni di navigazione.</summary>
public class TechnicianAbsenceModel : BaseIdModel
{
    public int TechnicianId { get; set; }
    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }
    public string Reason { get; set; } = string.Empty;
}
