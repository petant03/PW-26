using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Dati per creare un intervento; la competenza richiesta si ricava dal tipo di impianto.</summary>
public class CreateInterventionRequest
{
    public int PlantId { get; set; }
    public InterventionType Type { get; set; }
    public InterventionPriority Priority { get; set; }
    public int EstimatedMinutes { get; set; }
    public DateTimeOffset ExpirationDate { get; set; }
    public string Description { get; set; } = string.Empty;
}
