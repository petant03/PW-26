# Tool del server MCP — sintesi per il report

Versione compatta di [`../mcp-tools.md`](../mcp-tools.md), che resta il riferimento completo (parametri uno per uno, errori, esempi di chiamata). Per «Descrizione dei principali aspetti progettuali».

Il server espone **14 tool**: 9 di lettura e 5 di scrittura. Ogni ruolo vede solo i propri (Pianificatore 9, Amministrazione 8); un tool non consentito non compare nell'elenco.

## Convenzioni comuni

- Nomi in `snake_case`, descrizioni in inglese. Date in ISO 8601, istanti restituiti in UTC.
- Successo: testo JSON compatto, senza campi di audit. Errore: `isError: true` con `{"error":"CODICE","message":"..."}`; il messaggio dice come rimediare (tecnici qualificati, fasce libere).
- Argomenti mancanti, di tipo sbagliato o sconosciuti: `VALIDATION_ERROR` che nomina il parametro.
- Elenchi: `totalCount` e `items`, massimo 50 righe.
- I tool di scrittura dichiarano `readOnlyHint: false`: l'harness chiede la conferma dell'utente prima di eseguirli.

## Tool di lettura (nessun effetto sui dati)

| Tool | Ruolo | Scopo | Ingresso principale | Uscita |
|---|---|---|---|---|
| `search_customers` | P, A | Cerca clienti per frammento del nome | `query` | id, nome, tipo, contatti |
| `list_interventions` | P, A | Elenca interventi per scadenza, con filtri | `status`, `priority`, `unassigned_only`, `technician_id`, intervallo di date | interventi con cliente, impianto, stato, tecnico, orario |
| `get_intervention` | P, A | Un intervento per id | `intervention_id` | stessi campi di un elemento dell'elenco |
| `list_technicians` | P | Tecnici con orario e competenze | `skill` | id, nome, orario, competenze |
| `get_technician_availability` | P | Fasce libere di un tecnico in un giorno | `technician_id`, `date` | fasce libere o motivo di indisponibilità |
| `list_expiring_plant_checks` | P | Impianti con controllo periodico in scadenza | `within_days` | impianto, scadenza, giorni residui, interventi aperti |
| `list_contracts` | A | Contratti per data di fine | `status`, `expiring_within_days` | contratti con stato effettivo e canone |
| `get_contract_details` | A | Un contratto con impianti coperti | `contract_id` | contratto, impianti, interventi aperti |
| `list_practices` | A | Pratiche per scadenza | `status`, `type`, `expiring_within_days` | pratiche con scadenza e ritardo |

P = Pianificatore, A = Amministrazione.

## Tool di scrittura (richiedono conferma)

| Tool | Ruolo | Effetto sui dati | Ingresso principale | Errori tipici |
|---|---|---|---|---|
| `create_intervention` | P | Inserisce un intervento `Requested` | `plant_id`, `type`, `expiration_date`, `description` | `CONTRACT_EXPIRED`, duplicato aperto |
| `schedule_intervention` | P | Assegna tecnico e inizio, stato `Planned` | `intervention_id`, `technician_id`, `start` | `SKILL_MISMATCH`, `TECHNICIAN_UNAVAILABLE`, `EXPIRATION_DATE_EXCEEDED` |
| `reschedule_intervention` | P | Sposta un intervento `Planned` | `intervention_id`, `new_start`, `technician_id` (opz.) | come sopra, `INVALID_STATUS_TRANSITION` |
| `create_practice` | A | Inserisce una pratica `Open` | `customer_id`, `type`, `description` | duplicato non chiuso |
| `renew_contract` | A | Prolunga la scadenza, stato `Active` | `contract_id`, `months`, `annual_fee` (opz.) | tetto di 5 anni, contratto annullato |

I tool di scrittura non sono idempotenti: due chiamate producono due effetti (tranne dove un controllo sui duplicati le blocca).

## Codici di errore

| Codice | Significato (regola di business) |
|---|---|
| `NOT_FOUND` | l'id non esiste |
| `VALIDATION_ERROR` | parametro mancante, fuori intervallo o duplicato |
| `TECHNICIAN_UNAVAILABLE` | tecnico inattivo, fuori orario, in assenza o occupato (regole 1 e 3) |
| `SKILL_MISMATCH` | competenza non posseduta (regola 2) |
| `EXPIRATION_DATE_EXCEEDED` | la fine supera la scadenza (regola 4) |
| `CONTRACT_EXPIRED` | contratto scaduto o annullato (regola 5) |
| `INVALID_STATUS_TRANSITION` | stato che non consente l'operazione (regola 6) |

## Esempio completo

Chiamata:

```json
{"name":"schedule_intervention","arguments":{"intervention_id":41,"technician_id":3,"start":"2026-10-26T09:00:00Z"}}
```

Se il tecnico non ha la competenza, il server risponde con un errore leggibile dal modello, che può correggersi scegliendo uno dei tecnici indicati:

```json
{"error":"SKILL_MISMATCH","message":"..."}
```

(Il testo del messaggio elenca i tecnici qualificati; il testo esatto è nei log di valutazione, scenario 5.)
