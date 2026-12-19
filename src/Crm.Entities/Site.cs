namespace Crm.Entities;

/// <summary>Sede di un cliente in cui si trovano gli impianti.</summary>
public class Site : BaseIdEntity
{
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;

    public ICollection<Plant> Plants { get; set; } = [];
}
