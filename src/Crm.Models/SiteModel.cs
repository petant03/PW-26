namespace Crm.Models;

/// <summary>Rappresentazione di <c>Site</c> verso client e tool, senza relazioni di navigazione.</summary>
public class SiteModel : BaseIdModel
{
    public int CustomerId { get; set; }
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
}
