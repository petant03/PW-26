using Crm.Shared.Enums;

namespace Crm.Entities;

/// <summary>Cliente dell'impresa: privato, azienda o condominio.</summary>
public class Customer : BaseIdEntity
{
    public string Name { get; set; } = string.Empty;
    public CustomerType Type { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;

    public ICollection<Site> Sites { get; set; } = [];
    public ICollection<Contract> Contracts { get; set; } = [];
    public ICollection<Practice> Practices { get; set; } = [];
}
