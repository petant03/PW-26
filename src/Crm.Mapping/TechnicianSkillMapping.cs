using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="TechnicianSkill"/> e <see cref="TechnicianSkillModel"/>.</summary>
public static class TechnicianSkillMapping
{
    public static TechnicianSkillModel ToModel(this TechnicianSkill entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            TechnicianId = entity.TechnicianId,
            SkillId = entity.SkillId
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static TechnicianSkill ToEntity(this TechnicianSkillModel model) =>
        new()
        {
            Id = model.Id,
            TechnicianId = model.TechnicianId,
            SkillId = model.SkillId
        };
}
