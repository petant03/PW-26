namespace Crm.Models;

/// <summary>Pagina di contratti più il totale, così chi legge sa se l'elenco è stato troncato.</summary>
public class ContractListModel
{
    public int TotalCount { get; set; }
    public List<ContractListItemModel> Items { get; set; } = [];
}
