namespace Crm.Models;

/// <summary>Fasce libere di un tecnico in un giorno, dentro l'orario di lavoro e fuori da assenze e interventi.</summary>
public class TechnicianAvailabilityModel
{
    public int TechnicianId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public UnavailabilityReason UnavailabilityReason { get; set; }
    public List<TimeSlotModel> FreeSlots { get; set; } = [];
}
