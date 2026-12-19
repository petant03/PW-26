using Crm.Shared.Enums;

namespace Crm.Models;

/// <summary>Rappresentazione di <c>Customer</c> verso client e tool, senza relazioni di navigazione.</summary>
public class CustomerModel : BaseIdModel
{
    public string Name { get; set; } = string.Empty;
    public CustomerType Type { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}
