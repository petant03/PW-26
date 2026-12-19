using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="Site"/> e <see cref="SiteModel"/>.</summary>
public static class SiteMapping
{
    public static SiteModel ToModel(this Site entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            CustomerId = entity.CustomerId,
            Address = entity.Address,
            City = entity.City
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static Site ToEntity(this SiteModel model) =>
        new()
        {
            Id = model.Id,
            CustomerId = model.CustomerId,
            Address = model.Address,
            City = model.City
        };
}
