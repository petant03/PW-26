using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="Practice"/> e <see cref="PracticeModel"/>.</summary>
public static class PracticeMapping
{
    public static PracticeModel ToModel(this Practice entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            CustomerId = entity.CustomerId,
            Type = entity.Type,
            Status = entity.Status,
            OpenedAt = entity.OpenedAt,
            ExpirationDate = entity.ExpirationDate,
            Description = entity.Description
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static Practice ToEntity(this PracticeModel model) =>
        new()
        {
            Id = model.Id,
            CustomerId = model.CustomerId,
            Type = model.Type,
            Status = model.Status,
            OpenedAt = model.OpenedAt,
            ExpirationDate = model.ExpirationDate,
            Description = model.Description
        };
}
