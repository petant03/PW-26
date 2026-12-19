namespace Crm.Models;

/// <summary>Perché un tecnico non ha disponibilità in un giorno.</summary>
public enum UnavailabilityReason
{
    None,
    Inactive,
    Weekend,
    Absence
}
