using Crm.Entities;
using Crm.Models;
using Crm.Shared.Enums;

namespace Crm.Mapping;

/// <summary>Proiezioni compatte di <see cref="Contract"/>; richiedono cliente e impianti già caricati (per i dettagli anche le sedi).</summary>
public static class ContractListItemMapping
{
    public static ContractListItemModel ToListItem(this Contract entity, DateOnly today) =>
        FillCommon(new ContractListItemModel(), entity, today);

    public static ContractDetailsModel ToDetails(this Contract entity, DateOnly today, int openInterventionCount)
    {
        var details = FillCommon(new ContractDetailsModel(), entity, today);
        details.OpenInterventionCount = openInterventionCount;
        details.Plants = entity.Plants
            .OrderBy(p => p.Id)
            .Select(p => new ContractPlantModel
            {
                Id = p.Id,
                Type = p.Type,
                Description = p.Description,
                Site = $"{p.Site.Address}, {p.Site.City}"
            })
            .ToList();
        return details;
    }

    private static T FillCommon<T>(T model, Contract entity, DateOnly today) where T : ContractListItemModel
    {
        model.Id = entity.Id;
        model.CustomerId = entity.CustomerId;
        model.Customer = entity.Customer.Name;
        model.Type = entity.Type;
        model.Status = entity.Status == ContractStatus.Active && entity.EndDate < today ? ContractStatus.Expired : entity.Status;
        model.StartDate = entity.StartDate;
        model.EndDate = entity.EndDate;
        model.DaysToExpiry = entity.EndDate.DayNumber - today.DayNumber;
        model.ResponseSlaHours = entity.ResponseSlaHours;
        model.AnnualFee = entity.AnnualFee;
        model.PlantCount = entity.Plants.Count;
        return model;
    }
}
