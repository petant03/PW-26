using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="Technician"/> e <see cref="TechnicianModel"/>.</summary>
public static class TechnicianMapping
{
    public static TechnicianModel ToModel(this Technician entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            FullName = entity.FullName,
            WorkStart = entity.WorkStart,
            WorkEnd = entity.WorkEnd,
            IsActive = entity.IsActive
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static Technician ToEntity(this TechnicianModel model) =>
        new()
        {
            Id = model.Id,
            FullName = model.FullName,
            WorkStart = model.WorkStart,
            WorkEnd = model.WorkEnd,
            IsActive = model.IsActive
        };
}
