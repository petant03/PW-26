using Crm.Shared.Enums;

namespace Crm.Entities;

/// <summary>Impianto elettrico o idraulico soggetto a verifiche periodiche.</summary>
public class Plant : BaseIdEntity
{
    public int SiteId { get; set; }
    public Site Site { get; set; } = null!;
    public int? ContractId { get; set; }
    public Contract? Contract { get; set; }
    public PlantType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    /// <summary>Data dell'ultima verifica eseguita.</summary>
    public DateOnly? LastCheckDate { get; set; }
    /// <summary>Scadenza della prossima verifica periodica.</summary>
    public DateOnly? NextCheckDue { get; set; }

    public ICollection<Intervention> Interventions { get; set; } = [];
}
