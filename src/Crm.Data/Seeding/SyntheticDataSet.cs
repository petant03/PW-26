using Crm.Entities;

namespace Crm.Data.Seeding;

/// <summary>Grafo di entità generato, non ancora salvato. Sedi, impianti, assenze e note sono raggiungibili dalle liste.</summary>
public sealed record SyntheticDataSet(
    IReadOnlyList<Skill> Skills,
    IReadOnlyList<Customer> Customers,
    IReadOnlyList<Contract> Contracts,
    IReadOnlyList<Technician> Technicians,
    IReadOnlyList<Intervention> Interventions,
    IReadOnlyList<Practice> Practices)
{
    public IEnumerable<Site> Sites => Customers.SelectMany(c => c.Sites);
    public IEnumerable<Plant> Plants => Sites.SelectMany(s => s.Plants);
}
