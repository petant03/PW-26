# Diagramma di sequenza: un ciclo agentico completo

Caso: il Pianificatore scrive «Programma l'intervento 131 con il tecnico 5 lunedì 26 ottobre alle 9» (scenario 2 della valutazione, con il tecnico già scelto). Il ciclo fa una lettura, poi una scrittura che passa dalla conferma dell'utente, poi la risposta finale. Sorgente Mermaid.

```mermaid
sequenceDiagram
    autonumber
    actor U as Utente (Pianificatore)
    participant UI as Blazor (ChatViewModel)
    participant R as AgentRunner
    participant L as AgentLoop
    participant M as Modello (Ollama)
    participant C as McpToolClient
    participant S as Server MCP
    participant V as InterventionService
    participant D as Log (logs.db)

    U->>UI: scrive la richiesta
    UI->>R: RunAsync(ruolo, cronologia, messaggio)
    R->>C: connessione con il ruolo nell'intestazione
    R->>L: RunAsync(cronologia, messaggio)
    L->>C: ListToolsAsync()
    C->>S: tools/list (X-Role: Planner)
    S-->>C: solo i tool del Planner
    C-->>L: descrittori (con IsReadOnly)

    Note over L,M: giro 1 — il modello decide di leggere
    L->>M: messaggi + definizioni dei tool
    M-->>L: tool call get_intervention(131)
    L->>C: CallToolAsync(get_intervention)
    C->>S: tools/call
    S->>V: GetAsync(131)
    V-->>S: ServiceResult (successo)
    S-->>C: JSON compatto
    C-->>L: Success

    Note over L,M: giro 2 — il modello decide di scrivere
    L->>M: messaggi + risultato della lettura
    M-->>L: tool call schedule_intervention(131, 5, 2026-10-26T09:00Z)
    L->>L: il tool non è di sola lettura: serve conferma
    L->>UI: ConfirmAsync(richiesta)
    UI->>U: finestra «Pianifica intervento»
    U-->>UI: Conferma
    UI-->>L: Approve
    L->>C: CallToolAsync(schedule_intervention)
    C->>S: tools/call
    S->>V: ScheduleAsync(131, 5, inizio)
    V->>V: regole: competenza, scadenza, orari, assenze, sovrapposizioni
    V-->>S: ServiceResult (successo, intervento Planned)
    S-->>C: JSON compatto
    C-->>L: Success

    Note over L,M: giro 3 — risposta finale
    L->>M: messaggi + risultato della scrittura
    M-->>L: testo senza tool call
    L-->>R: AgentRunResult (Completed, passi, token)
    R->>D: WriteRunAsync (una riga Run, una per ogni Model e Tool)
    R-->>UI: risultato
    UI-->>U: mostra la risposta
```

## Varianti che il ciclo gestisce

Stesso schema, con un punto diverso:

- **Conferma negata** (alla finestra di conferma): `ConfirmAsync` restituisce Deny, il tool non viene chiamato, il risultato per il modello è `USER_DENIED`, il ciclo concede un ultimo giro **senza tool** perché il modello spieghi che non è stato fatto, e si ferma con `ConfirmationDenied`.
- **Errore del tool** (es. `SKILL_MISMATCH`): il server risponde con `isError` e un messaggio che dice come rimediare; il ciclo lo passa al modello, che può correggersi o spiegarlo all'utente.
- **Tool non disponibile** (inventato dal modello o non consentito al ruolo): risposta `TOOL_UNAVAILABLE` con l'elenco dei tool veri, senza disturbare utente né server.
- **Limiti**: massimo 8 chiamate al modello (`IterationLimit`), risultati dei tool tagliati a 10.000 caratteri con avviso, risposta del modello interrotta dal limite di token → `ModelFailure`.
