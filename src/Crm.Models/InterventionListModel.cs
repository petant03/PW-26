namespace Crm.Models;

/// <summary>Pagina di interventi più il totale, così chi legge sa se l'elenco è stato troncato.</summary>
public class InterventionListModel
{
    public int TotalCount { get; set; }
    public List<InterventionListItemModel> Items { get; set; } = [];
}
