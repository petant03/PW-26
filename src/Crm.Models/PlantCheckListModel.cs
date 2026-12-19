namespace Crm.Models;

/// <summary>Pagina di verifiche in scadenza più il totale, così chi legge sa se l'elenco è stato troncato.</summary>
public class PlantCheckListModel
{
    public int TotalCount { get; set; }
    public List<PlantCheckItemModel> Items { get; set; } = [];
}
