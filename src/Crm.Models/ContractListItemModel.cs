using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Contratto in forma compatta per i tool: niente campi di audit.</summary>
public class ContractListItemModel
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string Customer { get; set; } = string.Empty;
    public ContractType Type { get; set; }

    /// <summary>Stato effettivo: <c>Expired</c> anche se in archivio è ancora <c>Active</c> ma la data di fine è passata.</summary>
    public ContractStatus Status { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    /// <summary>Giorni da oggi alla scadenza; negativo se già scaduto.</summary>
    public int DaysToExpiry { get; set; }

    public int ResponseSlaHours { get; set; }
    public decimal AnnualFee { get; set; }
    public int PlantCount { get; set; }
}
