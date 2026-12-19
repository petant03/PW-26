using Crm.Entities;
using Crm.Shared.Enums;

namespace Crm.Services.Contracts;

public static class ContractRules
{
    /// <summary>Un contratto copre nuovi interventi solo se è attivo e la sua data di fine non è passata.</summary>
    public static bool IsUsable(Contract contract, DateOnly today) =>
        contract.Status == ContractStatus.Active && contract.EndDate >= today;
}
