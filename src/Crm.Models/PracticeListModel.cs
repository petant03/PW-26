namespace Crm.Models;

/// <summary>Pagina di pratiche più il totale, così chi legge sa se l'elenco è stato troncato.</summary>
public class PracticeListModel
{
    public int TotalCount { get; set; }
    public List<PracticeListItemModel> Items { get; set; } = [];
}
