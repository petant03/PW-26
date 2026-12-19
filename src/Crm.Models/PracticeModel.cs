using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Rappresentazione di <c>Practice</c> verso client e tool, senza relazioni di navigazione.</summary>
public class PracticeModel : BaseIdModel
{
    public int CustomerId { get; set; }
    public PracticeType Type { get; set; }
    public PracticeStatus Status { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public DateTimeOffset ExpirationDate { get; set; }
    public string Description { get; set; } = string.Empty;
}
