using Crm.Entities;
using Crm.Models;

namespace Crm.Mapping;

/// <summary>Conversioni tra <see cref="TechnicianAbsence"/> e <see cref="TechnicianAbsenceModel"/>.</summary>
public static class TechnicianAbsenceMapping
{
    public static TechnicianAbsenceModel ToModel(this TechnicianAbsence entity) =>
        new()
        {
            Id = entity.Id,
            CreatedUtc = entity.CreatedUtc,
            UpdatedUtc = entity.UpdatedUtc,
            TechnicianId = entity.TechnicianId,
            From = entity.From,
            To = entity.To,
            Reason = entity.Reason
        };

    /// <summary>Non copia i campi di audit: li compila l'interceptor di <c>Crm.Data</c>.</summary>
    public static TechnicianAbsence ToEntity(this TechnicianAbsenceModel model) =>
        new()
        {
            Id = model.Id,
            TechnicianId = model.TechnicianId,
            From = model.From,
            To = model.To,
            Reason = model.Reason
        };
}
