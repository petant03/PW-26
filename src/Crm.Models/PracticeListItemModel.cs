using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Pratica amministrativa in forma compatta per i tool: niente campi di audit.</summary>
public class PracticeListItemModel
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public string Customer { get; set; } = string.Empty;
    public PracticeType Type { get; set; }
    public PracticeStatus Status { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public DateTimeOffset ExpirationDate { get; set; }

    /// <summary>Giorni da oggi alla scadenza; negativo se già scaduta.</summary>
    public int DaysToExpiry { get; set; }

    /// <summary>Scaduta e non ancora chiusa.</summary>
    public bool IsOverdue { get; set; }

    public string Description { get; set; } = string.Empty;
}
