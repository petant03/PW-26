using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Proiezione compatta di <see cref="Technician"/>; richiede le competenze già caricate.</summary>
public static class TechnicianListItemMapping
{
    public static TechnicianListItemModel ToListItem(this Technician entity) =>
        new()
        {
            Id = entity.Id,
            FullName = entity.FullName,
            WorkStart = entity.WorkStart,
            WorkEnd = entity.WorkEnd,
            IsActive = entity.IsActive,
            Skills = entity.Skills.Select(s => s.Skill.Name).Order().ToList()
        };
}
