namespace Crm.Shared.Enums;

/// <summary>Stato di un intervento: Requested → Planned → InProgress → Completed, oppure Cancelled.</summary>
public enum InterventionStatus
{
    Requested,
    Planned,
    InProgress,
    Completed,
    Cancelled
}
