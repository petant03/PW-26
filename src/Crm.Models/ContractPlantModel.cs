using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Impianto coperto da un contratto.</summary>
public class ContractPlantModel
{
    public int Id { get; set; }
    public PlantType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public string Site { get; set; } = string.Empty;
}
