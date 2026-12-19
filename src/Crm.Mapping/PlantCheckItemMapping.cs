using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Proiezione compatta di <see cref="Plant"/>; richiede sede e cliente già caricati e <c>NextCheckDue</c> valorizzata.</summary>
public static class PlantCheckItemMapping
{
    public static PlantCheckItemModel ToCheckItem(this Plant entity, DateOnly today, int openInterventionCount)
    {
        var due = entity.NextCheckDue!.Value;
        return new PlantCheckItemModel
        {
            PlantId = entity.Id,
            Customer = entity.Site.Customer.Name,
            Site = $"{entity.Site.Address}, {entity.Site.City}",
            Type = entity.Type,
            Description = entity.Description,
            LastCheckDate = entity.LastCheckDate,
            NextCheckDue = due,
            DaysToDue = due.DayNumber - today.DayNumber,
            IsOverdue = due < today,
            ContractId = entity.ContractId,
            OpenInterventionCount = openInterventionCount
        };
    }
}
