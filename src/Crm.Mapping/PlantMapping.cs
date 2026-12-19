using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="Plant"/> e <see cref="PlantModel"/>.</summary>
public static class PlantMapping
{
    public static PlantModel ToModel(this Plant entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            SiteId = entity.SiteId,
            ContractId = entity.ContractId,
            Type = entity.Type,
            Description = entity.Description,
            LastCheckDate = entity.LastCheckDate,
            NextCheckDue = entity.NextCheckDue
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static Plant ToEntity(this PlantModel model) =>
        new()
        {
            Id = model.Id,
            SiteId = model.SiteId,
            ContractId = model.ContractId,
            Type = model.Type,
            Description = model.Description,
            LastCheckDate = model.LastCheckDate,
            NextCheckDue = model.NextCheckDue
        };
}
