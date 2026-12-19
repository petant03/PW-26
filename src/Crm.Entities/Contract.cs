using Crm.Shared.Enums;

namespace Crm.Entities;

/// <summary>Contratto di manutenzione di un cliente.</summary>
public class Contract : BaseIdEntity
{
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public ContractType Type { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public ContractStatus Status { get; set; }
    /// <summary>Tempo massimo di risposta garantito, in ore.</summary>
    public int ResponseSlaHours { get; set; }
    public decimal AnnualFee { get; set; }

    public ICollection<Plant> Plants { get; set; } = [];
    public ICollection<Intervention> Interventions { get; set; } = [];
}
