using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="InterventionNote"/> e <see cref="InterventionNoteModel"/>.</summary>
public static class InterventionNoteMapping
{
    public static InterventionNoteModel ToModel(this InterventionNote entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            InterventionId = entity.InterventionId,
            AuthorRole = entity.AuthorRole,
            Text = entity.Text
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static InterventionNote ToEntity(this InterventionNoteModel model) =>
        new()
        {
            Id = model.Id,
            InterventionId = model.InterventionId,
            AuthorRole = model.AuthorRole,
            Text = model.Text
        };
}
