using System.ComponentModel.DataAnnotations;

namespace Crm.Entities;

/// <summary>Base di tutte le entità: chiave e campi di audit, compilati dall'interceptor di <c>Crm.Data</c>.</summary>
public class BaseIdEntity
{
    [Key] public int Id { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}
