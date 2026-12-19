namespace Crm.Models;

public class ContractDetailsModel : ContractListItemModel
{
    public List<ContractPlantModel> Plants { get; set; } = [];

    /// <summary>Interventi ancora da fare (<c>Requested</c>, <c>Planned</c>, <c>InProgress</c>) legati al contratto.</summary>
    public int OpenInterventionCount { get; set; }
}
