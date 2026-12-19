using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="Intervention"/> e <see cref="InterventionModel"/>.</summary>
public static class InterventionMapping
{
    public static InterventionModel ToModel(this Intervention entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            PlantId = entity.PlantId,
            ContractId = entity.ContractId,
            Type = entity.Type,
            Priority = entity.Priority,
            Status = entity.Status,
            RequiredSkillId = entity.RequiredSkillId,
            EstimatedMinutes = entity.EstimatedMinutes,
            ExpirationDate = entity.ExpirationDate,
            ScheduledStart = entity.ScheduledStart,
            ScheduledEnd = entity.ScheduledEnd,
            TechnicianId = entity.TechnicianId,
            Description = entity.Description
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static Intervention ToEntity(this InterventionModel model) =>
        new()
        {
            Id = model.Id,
            PlantId = model.PlantId,
            ContractId = model.ContractId,
            Type = model.Type,
            Priority = model.Priority,
            Status = model.Status,
            RequiredSkillId = model.RequiredSkillId,
            EstimatedMinutes = model.EstimatedMinutes,
            ExpirationDate = model.ExpirationDate,
            ScheduledStart = model.ScheduledStart,
            ScheduledEnd = model.ScheduledEnd,
            TechnicianId = model.TechnicianId,
            Description = model.Description
        };
}
