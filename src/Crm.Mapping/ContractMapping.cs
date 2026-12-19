using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="Contract"/> e <see cref="ContractModel"/>.</summary>
public static class ContractMapping
{
    public static ContractModel ToModel(this Contract entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            CustomerId = entity.CustomerId,
            Type = entity.Type,
            StartDate = entity.StartDate,
            EndDate = entity.EndDate,
            Status = entity.Status,
            ResponseSlaHours = entity.ResponseSlaHours,
            AnnualFee = entity.AnnualFee
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static Contract ToEntity(this ContractModel model) =>
        new()
        {
            Id = model.Id,
            CustomerId = model.CustomerId,
            Type = model.Type,
            StartDate = model.StartDate,
            EndDate = model.EndDate,
            Status = model.Status,
            ResponseSlaHours = model.ResponseSlaHours,
            AnnualFee = model.AnnualFee
        };
}
