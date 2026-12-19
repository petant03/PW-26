namespace Crm.Models;

/// <summary>Codici di errore di business restituiti dai service e riportati dai tool MCP.</summary>
public enum ErrorCode
{
    NotFound,
    ValidationError,
    TechnicianUnavailable,
    SkillMismatch,
    ExpirationDateExceeded,
    ContractExpired,
    InvalidStatusTransition
}
