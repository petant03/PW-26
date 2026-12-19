namespace Crm.Models;

/// <summary>Fascia oraria libera, in UTC.</summary>
public class TimeSlotModel
{
    public DateTimeOffset Start { get; set; }
    public DateTimeOffset End { get; set; }
}
