namespace Crm.Entities;

/// <summary>Assenza di un tecnico (ferie, permessi).</summary>
public class TechnicianAbsence : BaseIdEntity
{
    public int TechnicianId { get; set; }
    public Technician Technician { get; set; } = null!;
    public DateTimeOffset From { get; set; }
    public DateTimeOffset To { get; set; }
    public string Reason { get; set; } = string.Empty;
}
