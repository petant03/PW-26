using Crm.Shared;

namespace Crm.Entities;

/// <summary>Nota su un intervento, condivisa tra i ruoli. La data è <see cref="BaseIdEntity.CreatedUtc"/>.</summary>
public class InterventionNote : BaseIdEntity
{
    public int InterventionId { get; set; }
    public Intervention Intervention { get; set; } = null!;
    public UserRole AuthorRole { get; set; }
    public string Text { get; set; } = string.Empty;
}
