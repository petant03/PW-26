using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Proiezione compatta di <see cref="Intervention"/>; richiede impianto, sede, cliente, competenza e tecnico già caricati.</summary>
public static class InterventionListItemMapping
{
    public static InterventionListItemModel ToListItem(this Intervention entity) =>
        new()
        {
            Id = entity.Id,
            Customer = entity.Plant.Site.Customer.Name,
            Site = $"{entity.Plant.Site.Address}, {entity.Plant.Site.City}",
            PlantId = entity.PlantId,
            Plant = entity.Plant.Description,
            Type = entity.Type,
            Priority = entity.Priority,
            Status = entity.Status,
            RequiredSkill = entity.RequiredSkill.Name,
            EstimatedMinutes = entity.EstimatedMinutes,
            ExpirationDate = entity.ExpirationDate,
            ScheduledStart = entity.ScheduledStart,
            ScheduledEnd = entity.ScheduledEnd,
            TechnicianId = entity.TechnicianId,
            Technician = entity.Technician?.FullName,
            Description = entity.Description
        };
}
