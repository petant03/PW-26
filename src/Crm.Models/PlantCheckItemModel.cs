using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Impianto con una verifica periodica in scadenza, in forma compatta per i tool.</summary>
public class PlantCheckItemModel
{
    public int PlantId { get; set; }
    public string Customer { get; set; } = string.Empty;
    public string Site { get; set; } = string.Empty;
    public PlantType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateOnly? LastCheckDate { get; set; }
    public DateOnly NextCheckDue { get; set; }

    /// <summary>Giorni da oggi alla scadenza; negativo se la verifica è in ritardo.</summary>
    public int DaysToDue { get; set; }

    public bool IsOverdue { get; set; }

    /// <summary>Contratto che copre l'impianto, se c'è.</summary>
    public int? ContractId { get; set; }

    /// <summary>Interventi già aperti sull'impianto (<c>Requested</c>, <c>Planned</c>, <c>InProgress</c>): evita di crearne di doppi.</summary>
    public int OpenInterventionCount { get; set; }
}
