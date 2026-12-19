using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Rappresentazione di <c>Contract</c> verso client e tool, senza relazioni di navigazione.</summary>
public class ContractModel : BaseIdModel
{
    public int CustomerId { get; set; }
    public ContractType Type { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public ContractStatus Status { get; set; }
    public int ResponseSlaHours { get; set; }
    public decimal AnnualFee { get; set; }
}
