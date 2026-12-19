namespace Agent.Core.Mcp;

/// <summary>Esito di una richiesta di tool, dal punto di vista del ciclo agentico (gli ultimi due non vengono mai dal server).</summary>
public enum ToolOutcome
{
    /// <summary>Il tool ha risposto con un risultato.</summary>
    Success,

    /// <summary>Il tool ha risposto con un errore strutturato (regola di business, argomenti non validi).</summary>
    ToolError,

    /// <summary>Il server ha rifiutato la chiamata a livello di protocollo (tool inesistente o non consentito al ruolo).</summary>
    Unavailable,

    /// <summary>Nessuna risposta entro il tempo massimo.</summary>
    TimedOut,

    /// <summary>L'utente ha rifiutato la conferma: il tool non è stato eseguito.</summary>
    Denied,

    /// <summary>Non eseguito perché una richiesta precedente dello stesso turno è stata rifiutata.</summary>
    Skipped
}
