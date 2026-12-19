using Crm.Shared.Enums;

namespace Crm.Entities;

/// <summary>Pratica amministrativa di un cliente (preventivo, rinnovo, reclamo, contestazione).</summary>
public class Practice : BaseIdEntity
{
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public PracticeType Type { get; set; }
    public PracticeStatus Status { get; set; }
    public DateTimeOffset OpenedAt { get; set; }
    public DateTimeOffset ExpirationDate { get; set; }
    public string Description { get; set; } = string.Empty;
}
