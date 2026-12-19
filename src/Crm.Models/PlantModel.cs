using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Rappresentazione di <c>Plant</c> verso client e tool, senza relazioni di navigazione.</summary>
public class PlantModel : BaseIdModel
{
    public int SiteId { get; set; }
    public int? ContractId { get; set; }
    public PlantType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateOnly? LastCheckDate { get; set; }
    public DateOnly? NextCheckDue { get; set; }
}
