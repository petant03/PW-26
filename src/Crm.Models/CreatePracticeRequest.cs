using Crm.Shared.Enums;

namespace Crm.Models;

public class CreatePracticeRequest
{
    public int CustomerId { get; set; }
    public PracticeType Type { get; set; }
    public string Description { get; set; } = string.Empty;

    /// <summary>Se nulla, la pratica scade dopo <c>PracticeService.DefaultDeadlineDays</c> giorni.</summary>
    public DateTimeOffset? ExpirationDate { get; set; }
}
