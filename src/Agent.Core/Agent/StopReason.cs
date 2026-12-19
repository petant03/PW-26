namespace Agent.Core.Agent;

/// <summary>Perché il ciclo si è fermato.</summary>
public enum StopReason
{
    /// <summary>Il modello ha dato la risposta finale.</summary>
    Completed,

    /// <summary>Raggiunto il numero massimo di chiamate al modello senza una risposta finale.</summary>
    IterationLimit,

    /// <summary>L'utente ha rifiutato una scrittura; il modello ha avuto un ultimo turno, senza tool, per spiegarlo.</summary>
    ConfirmationDenied,

    /// <summary>Il modello non è raggiungibile o la risposta è inutilizzabile (rete, timeout, risposta troncata).</summary>
    ModelFailure
}
