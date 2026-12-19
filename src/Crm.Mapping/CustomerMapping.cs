using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="Customer"/> e <see cref="CustomerModel"/>.</summary>
public static class CustomerMapping
{
    public static CustomerModel ToModel(this Customer entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            Name = entity.Name,
            Type = entity.Type,
            Email = entity.Email,
            Phone = entity.Phone
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static Customer ToEntity(this CustomerModel model) =>
        new()
        {
            Id = model.Id,
            Name = model.Name,
            Type = model.Type,
            Email = model.Email,
            Phone = model.Phone
        };
}
