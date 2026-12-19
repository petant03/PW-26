using Crm.Entities;
using Crm.Models;
using Crm.Shared.Enums;

namespace Crm.Mapping;

/// <summary>Proiezione compatta di <see cref="Practice"/>; richiede il cliente già caricato.</summary>
public static class PracticeListItemMapping
{
    public static PracticeListItemModel ToListItem(this Practice entity, DateTimeOffset now) =>
        new()
        {
            Id = entity.Id,
            CustomerId = entity.CustomerId,
            Customer = entity.Customer.Name,
            Type = entity.Type,
            Status = entity.Status,
            OpenedAt = entity.OpenedAt,
            ExpirationDate = entity.ExpirationDate,
            DaysToExpiry = DateOnly.FromDateTime(entity.ExpirationDate.UtcDateTime).DayNumber - DateOnly.FromDateTime(now.UtcDateTime).DayNumber,
            IsOverdue = entity.Status != PracticeStatus.Closed && entity.ExpirationDate < now,
            Description = entity.Description
        };
}
