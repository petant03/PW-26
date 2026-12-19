# Snippet commentati

Due estratti obbligatori dalla traccia: il ciclo agentico e un tool. Il codice è quello del repository, accorciato dove indicato con `// ...`; i commenti in italiano sono aggiunti per il report e non sono nei file. Percorsi: `src/Agent.Core/Agent/AgentLoop.cs` e `src/Crm.McpServer/Tools/InterventionTools.cs`.

## 1. Il ciclo agentico (`AgentLoop.RunAsync`)

```csharp
// Dipendenze iniettate: modello, client MCP, gestore della conferma, opzioni, orologio
public sealed class AgentLoop(ILlmProvider llm, IMcpToolClient tools,
    IConfirmationHandler confirmation, AgentOptions options, TimeProvider time)
{
    public async Task<AgentRunResult> RunAsync(IReadOnlyList<ChatMessage> history, string userMessage, /* ... */)
    {
        // I tool si chiedono al server a ogni richiesta: l'elenco dipende dal ruolo
        var available = (await tools.ListToolsAsync(cancellationToken)).ToDictionary(t => t.Definition.Name);
        var definitions = available.Values.Select(t => t.Definition).ToList();

        history = HistoryTrimmer.Trim(history, options.MaxHistoryTurns, options.MaxHistoryTokens);
        var added = new List<ChatMessage> { ChatMessage.User(userMessage) };
        // ...

        // Il limite di iterazioni è la prima condizione di arresto
        for (var iteration = 1; iteration <= options.MaxIterations; iteration++)
        {
            var (response, failure) = await CallModelAsync(history, added, definitions, cancellationToken);
            if (response is null)
                return Finish(StopReason.ModelFailure, error: failure);   // rete o risposta illeggibile

            // Risposta troncata dal limite di token: potrebbe contenere mezza chiamata a tool,
            // meglio fermarsi che agire su un comando incompleto
            if (response.FinishReason == LlmFinishReason.Length)
                return Finish(StopReason.ModelFailure, response.Message.Content, "The model's answer was cut by the output token limit.");

            added.Add(response.Message);
            if (response.Message.ToolCalls.Count == 0)
                return Finish(StopReason.Completed, response.Message.Content);   // risposta finale

            var denied = false;
            foreach (var call in response.Message.ToolCalls)
            {
                // Se l'utente ha rifiutato una scrittura, le chiamate successive dello stesso giro non partono
                var step = denied ? Skipped(iteration, call) : await ExecuteAsync(iteration, call, available, cancellationToken);
                Record(step);                                              // log e avanzamento
                added.Add(ChatMessage.ToolResult(call, ClipForModel(step.Result)));   // il risultato torna al modello
                denied |= step.Outcome == ToolOutcome.Denied;
            }

            // Rifiuto: un ultimo turno senza tool, perché il modello lo comunichi all'utente
            if (denied)
                return await ExplainDenialAsync(/* ... */);
        }

        return Finish(StopReason.IterationLimit, /* ultima risposta del modello */);
    }
}
```

**Punti da spiegare**

- **Il ciclo è un `for` con tetto fisso** (8 giri): il modello non può girare all'infinito. Ogni uscita ha un motivo esplicito (`StopReason`: `Completed`, `IterationLimit`, `ConfirmationDenied`, `ModelFailure`).
- **Il modello propone, l'harness decide.** Il modello restituisce solo la richiesta di un tool; è `ExecuteAsync` a eseguirlo, dopo i controlli sotto.
- **Un rifiuto è un esito normale, non un'eccezione.** Il ciclo chiude con un turno senza tool e la scrittura non viene riprovata.
- **Nessuno stato interno.** La cronologia entra come parametro e le novità escono in `NewMessages`: il ciclo è testabile con un modello finto (`FakeLlmProvider`).

### Esecuzione di un singolo tool (`ExecuteAsync`)

```csharp
// Il modello può inventare un tool: si risponde subito, senza disturbare utente e server,
// elencando i nomi validi perché si corregga
if (!available.TryGetValue(call.Name, out var tool))
    return new ToolStep(/* ... */ ToolOutcome.Unavailable, Error("TOOL_UNAVAILABLE", message), /* ... */);

// Regola della traccia: nessuna scrittura senza conferma.
// Un tool è considerato di scrittura a meno che dichiari esplicitamente readOnly
var needsConfirmation = !tool.IsReadOnly;
if (needsConfirmation)
{
    var decision = await confirmation.ConfirmAsync(new ConfirmationRequest(call.Name, call.ArgumentsJson, tool.Definition.Description), cancellationToken);
    started = time.GetTimestamp();   // il tempo di riflessione dell'utente non è tempo del tool
    if (!decision.Approved)
        return new ToolStep(/* ... */ ToolOutcome.Denied,
            Error("USER_DENIED", "The user declined this action. It was NOT performed. Do not try it again ..."), /* ... */);
}

var result = await tools.CallToolAsync(call.Name, call.ArgumentsJson, cancellationToken);
```

Il default è prudente: un tool senza il suggerimento `readOnlyHint: true` richiede conferma. Se un tool di scrittura venisse dichiarato male, l'errore sarebbe «chiede conferma di troppo», non «scrive senza chiedere».

## 2. Un tool del server MCP (`schedule_intervention`)

```csharp
[McpServerToolType]
public class InterventionTools(IInterventionService interventions)
{
    // ReadOnly = false: l'harness chiederà la conferma. Non idempotente: due chiamate producono due effetti
    [McpServerTool(Name = "schedule_intervention", ReadOnly = false, Destructive = false, Idempotent = false)]
    // La descrizione è ciò che il modello legge: dice cosa fa, le regole e come rimediare in caso di errore
    [Description(
        "WRITE. Assign a technician and a start time to an intervention that is 'Requested'; it becomes 'Planned'. " +
        "... On failure the error lists qualified technicians or free slots; use get_technician_availability to find a slot first.")]
    // Il permesso per ruolo è applicato dal server: il Pianificatore vede il tool, l'Amministrazione no
    [AllowedRoles(UserRole.Planner)]
    public async Task<CallToolResult> ScheduleIntervention(
        // Anche le descrizioni dei parametri servono al modello (es. da quale tool ricavare l'id)
        [Description("Intervention id, as returned by list_interventions. It must be 'Requested'.")] int intervention_id,
        [Description("Technician id, as returned by list_technicians.")] int technician_id,
        [Description("Start date-time (ISO 8601, e.g. '2026-10-26T09:00:00Z'; UTC if no zone). Must not be in the past.")] string start,
        CancellationToken cancellationToken = default)
    {
        // Il tool valida il minimo (qui solo il formato della data)...
        if (!ToolArgs.TryParseRequiredInstant(start, nameof(start), out var startAt, out var error)) return error;
        // ...e delega al service: le sei regole di business non stanno qui
        return ToolResults.From(await interventions.ScheduleAsync(intervention_id, technician_id, startAt, cancellationToken));
    }
}
```

**Punti da spiegare**

- **Tool sottile.** Due righe di logica: leggere la data e chiamare il service. Competenza, orario, assenze, sovrapposizioni e scadenza sono nel service (`InterventionService`) e coperte dai test di `Crm.Tests`.
- **`ToolResults.From` traduce il risultato tipizzato del service** (successo o errore con codice) in un esito MCP: JSON compatto in caso di successo, `isError: true` con `{"error":"CODICE","message":"..."}` in caso di errore. Il messaggio dice come rimediare, così il modello può riprovare con un tecnico qualificato o una fascia libera.
- **Il contratto con il modello è nelle descrizioni.** Le descrizioni dei parametri sono state precisate in fase 5 dopo che il modello confondeva gli id (vedi `docs/phase5-summary.md`).

## Note per la revisione

- Gli estratti sono accorciati con `// ...`: nel report conviene tenerli entro una pagina ciascuno; se il limite di lunghezza è stretto, il secondo snippet può perdere i parametri e restare la firma più il corpo.
- Se il codice cambia prima della consegna, gli estratti vanno riconfrontati con i file.
