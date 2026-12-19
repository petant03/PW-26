using Crm.Shared;

namespace Crm.Models;

/// <summary>Rappresentazione di <c>InterventionNote</c> verso client e tool, senza relazioni di navigazione.</summary>
public class InterventionNoteModel : BaseIdModel
{
    public int InterventionId { get; set; }
    public UserRole AuthorRole { get; set; }
    public string Text { get; set; } = string.Empty;
}
