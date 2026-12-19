using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Filtri per l'elenco dei contratti; lo stato è quello effettivo (un contratto attivo con data di fine passata è scaduto).</summary>
public class ContractFilter
{
    public ContractStatus? Status { get; set; }
    public int? CustomerId { get; set; }

    /// <summary>Contratti attivi che scadono entro questo numero di giorni da oggi; incompatibile con uno stato diverso da <c>Active</c>.</summary>
    public int? ExpiringWithinDays { get; set; }
}
