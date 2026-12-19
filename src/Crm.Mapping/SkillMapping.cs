using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="Skill"/> e <see cref="SkillModel"/>.</summary>
public static class SkillMapping
{
    public static SkillModel ToModel(this Skill entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            Name = entity.Name
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static Skill ToEntity(this SkillModel model) =>
        new()
        {
            Id = model.Id,
            Name = model.Name
        };
}
