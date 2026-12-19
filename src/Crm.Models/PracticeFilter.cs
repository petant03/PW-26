using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Filtri per l'elenco delle pratiche; tutti facoltativi e combinabili.</summary>
public class PracticeFilter
{
    /// <summary>Se indicato, ha la precedenza su <see cref="IncludeClosed"/>.</summary>
    public PracticeStatus? Status { get; set; }

    public PracticeType? Type { get; set; }
    public int? CustomerId { get; set; }

    /// <summary>Pratiche non chiuse con scadenza entro N giorni da oggi, comprese quelle già scadute.</summary>
    public int? ExpiringWithinDays { get; set; }

    /// <summary>Per impostazione predefinita le pratiche chiuse non compaiono.</summary>
    public bool IncludeClosed { get; set; }
}
