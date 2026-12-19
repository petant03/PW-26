# Tool del server MCP — riferimento

Server `Crm.McpServer`, endpoint `POST /mcp` (MCP su HTTP, senza stato). Il ruolo si passa nell'intestazione `X-Role` (`Planner` o `Administration`) a ogni richiesta: mancante o non valida → HTTP 400 `INVALID_ROLE`. Un tool non consentito al ruolo non compare nell'elenco e, se chiamato, risponde "Unknown tool" (come se non esistesse).

## Matrice dei tool per ruolo

| Tool | Tipo | Planner | Administration |
|---|---|:-:|:-:|
| `search_customers` | lettura | ✔ | ✔ |
| `list_interventions` | lettura | ✔ | ✔ |
| `get_intervention` | lettura | ✔ | ✔ |
| `list_technicians` | lettura | ✔ | |
| `get_technician_availability` | lettura | ✔ | |
| `list_expiring_plant_checks` | lettura | ✔ | |
| `list_contracts` | lettura | | ✔ |
| `get_contract_details` | lettura | | ✔ |
| `list_practices` | lettura | | ✔ |
| `create_intervention` | **scrittura** | ✔ | |
| `schedule_intervention` | **scrittura** | ✔ | |
| `reschedule_intervention` | **scrittura** | ✔ | |
| `create_practice` | **scrittura** | | ✔ |
| `renew_contract` | **scrittura** | | ✔ |

Totale: Planner 9 tool, Administration 8.

## Convenzioni comuni

- **Nomi** in `snake_case`, descrizioni in inglese. I parametri enum e le date sono stringhe: se il valore è sbagliato l'errore elenca quelli ammessi.
- **Date e orari**: ISO 8601; senza fuso valgono UTC. Le date di calendario sono `yyyy-MM-dd`. Tutti gli istanti restituiti sono UTC, nella forma corta `2026-10-26T09:00:00Z`.
- **Successo**: un testo JSON compatto (campi in camelCase, valori nulli omessi, enum come testo, nessun campo di audit `CreatedUtc`/`UpdatedUtc`).
- **Errore**: risultato con `isError: true` e testo `{"error":"CODICE","message":"..."}`. Il messaggio dice come rimediare (tecnici qualificati, fasce libere, ruolo che deve intervenire).
- **Argomenti**: mancanti, di tipo sbagliato o sconosciuti vengono rifiutati con `VALIDATION_ERROR` e un messaggio che nomina il parametro.
- **Elenchi**: restituiscono `totalCount` e `items`; `max_results` ha predefinito 20 e massimo 50, per tenere i risultati corti.
- **Conferma dell'utente**: ogni tool dichiara `readOnlyHint`. I cinque di scrittura hanno `false` e descrizione che inizia con "WRITE."; l'harness chiede conferma a meno che il suggerimento sia esattamente `true`.

## Codici di errore

| Codice | Quando |
|---|---|
| `NOT_FOUND` | l'id indicato non esiste |
| `VALIDATION_ERROR` | parametro mancante, fuori intervallo, formato errato, duplicato di un elemento aperto |
| `TECHNICIAN_UNAVAILABLE` | tecnico inattivo, fuori orario, in assenza o già occupato (regole 1 e 3) |
| `SKILL_MISMATCH` | il tecnico non ha la competenza richiesta (regola 2) |
| `EXPIRATION_DATE_EXCEEDED` | la fine supera la scadenza dell'intervento (regola 4) |
| `CONTRACT_EXPIRED` | il contratto dell'impianto è scaduto o annullato (regola 5) |
| `INVALID_STATUS_TRANSITION` | lo stato non consente l'operazione (regola 6) |

---

## Tool di lettura

### `search_customers` — Planner, Administration
Cerca clienti per frammento del nome (senza distinzione di maiuscole, almeno 2 caratteri), ordinati per nome.

| Parametro | Tipo | Note |
|---|---|---|
| `query` | string, obbligatorio | es. `rossi` |
| `max_results` | int | predefinito 20, massimo 50 |

Uscita: elenco di clienti (`id`, `name`, `type`, `email`, `phone`). Nessun risultato → elenco vuoto, non un errore. Nessun effetto sui dati.

```json
{"name":"search_customers","arguments":{"query":"condominio"}}
```

### `list_interventions` — Planner, Administration
Elenca gli interventi per scadenza crescente. Un intervento è `Requested` finché non ha tecnico e orario, poi `Planned`.

| Parametro | Tipo | Note |
|---|---|---|
| `status` | string | `Requested`, `Planned`, `InProgress`, `Completed`, `Cancelled` |
| `priority` | string | `Low`, `Normal`, `High`, `Urgent` |
| `unassigned_only` | bool | senza tecnico e non annullati (da programmare) |
| `technician_id` | int | |
| `scheduled_from` / `scheduled_to` | string ISO | programmati nell'intervallo; `to` deve seguire `from` |
| `expires_before` | string ISO | scadenza prima di questo istante |
| `max_results` | int | predefinito 20, massimo 50 |

Uscita: `totalCount` e `items` con `id`, `customer`, `site`, `plantId`, `plant`, `type`, `priority`, `status`, `requiredSkill`, `estimatedMinutes`, `expirationDate`, `scheduledStart`, `scheduledEnd`, `technicianId`, `technician`, `description`. Nessun effetto sui dati.

```json
{"name":"list_interventions","arguments":{"unassigned_only":true,"priority":"Urgent","expires_before":"2026-10-30"}}
```

### `get_intervention` — Planner, Administration
Un intervento per id, in qualsiasi stato, con gli stessi campi di un elemento di `list_interventions`. Serve quando l'utente nomina un numero: l'elenco è limitato a 50 righe per scadenza e potrebbe non contenerlo (aggiunto dopo lo scenario 3 della fase 5).

| Parametro | Tipo | Note |
|---|---|---|
| `intervention_id` | int | obbligatorio |

Errore `NOT_FOUND` se l'id non esiste. Nessun effetto sui dati.

### `list_technicians` — Planner
Tecnici con orario di lavoro (UTC) e competenze, ordinati per nome. Solo gli attivi, salvo `include_inactive`.

| Parametro | Tipo | Note |
|---|---|---|
| `skill` | string | `Elettrica` o `Idraulica`; un nome sconosciuto restituisce i valori validi |
| `include_inactive` | bool | predefinito `false` |

Uscita: elenco con `id`, `fullName`, `workStart`, `workEnd`, `isActive`, `skills`. Nessun effetto sui dati.

```json
{"name":"list_technicians","arguments":{"skill":"Idraulica"}}
```

### `get_technician_availability` — Planner
Fasce libere di un tecnico in un giorno: dentro l'orario di lavoro, fuori da assenze e da altri interventi.

| Parametro | Tipo | Note |
|---|---|---|
| `technician_id` | int, obbligatorio | |
| `date` | string, obbligatorio | `yyyy-MM-dd` |
| `minimum_minutes` | int | 15-480, predefinito 30 |

Uscita: `technicianId`, `fullName`, `date`, `freeSlots` (`start`, `end`) e, se non ce ne sono, `unavailabilityReason` (`Inactive`, `Weekend`, `Absence`). Nessun effetto sui dati.

```json
{"name":"get_technician_availability","arguments":{"technician_id":3,"date":"2026-10-26","minimum_minutes":90}}
```

### `list_expiring_plant_checks` — Planner
Impianti con controllo periodico in scadenza o già scaduto, i più urgenti per primi.

| Parametro | Tipo | Note |
|---|---|---|
| `within_days` | int | 1-365, predefinito 30 |
| `include_overdue` | bool | predefinito `true` |
| `max_results` | int | predefinito 20, massimo 50 |

Uscita: `totalCount` e `items` con `plantId`, `customer`, `site`, `type`, `description`, `lastCheckDate`, `nextCheckDue`, `daysToDue` (negativo = scaduto), `isOverdue`, `contractId`, `openInterventionCount` (per non creare duplicati). Nessun effetto sui dati.

```json
{"name":"list_expiring_plant_checks","arguments":{"within_days":14}}
```

### `list_contracts` — Administration
Contratti per data di fine crescente. Lo stato è quello effettivo: un contratto con data di fine passata risulta `Expired`.

| Parametro | Tipo | Note |
|---|---|---|
| `status` | string | `Active`, `Expired`, `Cancelled` |
| `customer_id` | int | |
| `expiring_within_days` | int | 1-365, solo contratti attivi; non combinabile con altri stati |
| `max_results` | int | predefinito 20, massimo 50 |

Uscita: `totalCount` e `items` con `id`, `customerId`, `customer`, `type`, `status`, `startDate`, `endDate`, `daysToExpiry`, `responseSlaHours`, `annualFee`, `plantCount`. Nessun effetto sui dati.

```json
{"name":"list_contracts","arguments":{"expiring_within_days":60}}
```

### `get_contract_details` — Administration
Un contratto con gli impianti coperti e il numero di interventi aperti.

| Parametro | Tipo | Note |
|---|---|---|
| `contract_id` | int, obbligatorio | |

Uscita: i campi di `list_contracts` più `plants` (`id`, `type`, `description`, `site`) e `openInterventionCount`. Errore `NOT_FOUND` se l'id non esiste. Nessun effetto sui dati.

```json
{"name":"get_contract_details","arguments":{"contract_id":7}}
```

### `list_practices` — Administration
Pratiche amministrative (preventivi, rinnovi, reclami, contestazioni) per scadenza crescente. Le chiuse sono escluse salvo `include_closed` o `status: Closed`.

| Parametro | Tipo | Note |
|---|---|---|
| `status` | string | `Open`, `InProgress`, `Closed` (prevale su `include_closed`) |
| `type` | string | `Quote`, `Renewal`, `Complaint`, `Dispute` |
| `customer_id` | int | |
| `expiring_within_days` | int | 1-365, non chiuse, comprese quelle già scadute |
| `include_closed` | bool | predefinito `false` |
| `max_results` | int | predefinito 20, massimo 50 |

Uscita: `totalCount` e `items` con `id`, `customerId`, `customer`, `type`, `status`, `openedAt`, `expirationDate`, `daysToExpiry`, `isOverdue`, `description`. Nessun effetto sui dati.

```json
{"name":"list_practices","arguments":{"type":"Complaint","expiring_within_days":7}}
```

---

## Tool di scrittura (richiedono conferma dell'utente)

### `create_intervention` — Planner
Crea una richiesta di intervento su un impianto, in stato `Requested` senza tecnico né orario. La competenza richiesta deriva dal tipo di impianto.

| Parametro | Tipo | Note |
|---|---|---|
| `plant_id` | int, obbligatorio | da `list_expiring_plant_checks` o `get_contract_details` |
| `type` | string, obbligatorio | `Scheduled`, `Fault`, `Inspection` |
| `expiration_date` | string ISO, obbligatorio | nel futuro |
| `description` | string, obbligatorio | massimo 500 caratteri |
| `estimated_minutes` | int | 15-480, predefinito 60 |
| `priority` | string | predefinita `Normal` |

Effetti: inserisce un intervento. Errori: `CONTRACT_EXPIRED` (regola 5, deve rinnovare l'Administration), `VALIDATION_ERROR` (anche per un duplicato aperto: stesso impianto, tipo e descrizione, con l'id di quello esistente), `NOT_FOUND`. Non idempotente.

```json
{"name":"create_intervention","arguments":{"plant_id":12,"type":"Fault","priority":"Urgent","expiration_date":"2026-10-27T17:00:00Z","description":"Quadro elettrico senza corrente"}}
```

### `schedule_intervention` — Planner
Assegna tecnico e inizio a un intervento `Requested`, che passa a `Planned`. La fine è inizio + durata stimata.

| Parametro | Tipo | Note |
|---|---|---|
| `intervention_id` | int, obbligatorio | |
| `technician_id` | int, obbligatorio | |
| `start` | string ISO, obbligatorio | non nel passato |

Effetti: imposta tecnico, inizio, fine e stato. Errori: `SKILL_MISMATCH` (con i tecnici qualificati), `TECHNICIAN_UNAVAILABLE` (con le fasce libere), `EXPIRATION_DATE_EXCEEDED`, `INVALID_STATUS_TRANSITION`, `NOT_FOUND`. Ordine dei controlli: stato, attivo, competenza, scadenza, fine settimana e orario, assenza, sovrapposizione.

```json
{"name":"schedule_intervention","arguments":{"intervention_id":41,"technician_id":3,"start":"2026-10-26T09:00:00Z"}}
```

### `reschedule_intervention` — Planner
Sposta un intervento `Planned` a un nuovo inizio, con lo stesso tecnico o con un altro. Stesse regole di `schedule_intervention`.

| Parametro | Tipo | Note |
|---|---|---|
| `intervention_id` | int, obbligatorio | deve essere `Planned` |
| `new_start` | string ISO, obbligatorio | non nel passato |
| `technician_id` | int | omesso = stesso tecnico |

Effetti: aggiorna inizio, fine ed eventualmente il tecnico. Un intervento `Requested`, `InProgress`, `Completed` o `Cancelled` non si sposta (`INVALID_STATUS_TRANSITION`, regola 6).

```json
{"name":"reschedule_intervention","arguments":{"intervention_id":41,"new_start":"2026-10-27T14:00:00Z","technician_id":5}}
```

### `create_practice` — Administration
Apre una pratica amministrativa per un cliente, in stato `Open`.

| Parametro | Tipo | Note |
|---|---|---|
| `customer_id` | int, obbligatorio | da `search_customers` |
| `type` | string, obbligatorio | `Quote`, `Renewal`, `Complaint`, `Dispute` |
| `description` | string, obbligatorio | massimo 500 caratteri |
| `expiration_date` | string ISO | nel futuro; predefinita tra 30 giorni |

Effetti: inserisce una pratica. Errori: `VALIDATION_ERROR` (anche per un duplicato non chiuso con stesso cliente, tipo e descrizione), `NOT_FOUND`. Non idempotente.

```json
{"name":"create_practice","arguments":{"customer_id":5,"type":"Renewal","description":"Rinnovo del contratto annuale"}}
```

### `renew_contract` — Administration
Rinnova un contratto per N mesi e lo rende `Active`. Un contratto ancora valido si prolunga dalla data di fine; uno scaduto riparte da oggi.

| Parametro | Tipo | Note |
|---|---|---|
| `contract_id` | int, obbligatorio | |
| `months` | int | 1-36, predefinito 12 |
| `annual_fee` | decimal | omesso = canone attuale |

Effetti: aggiorna data di fine, stato ed eventualmente il canone. Non idempotente: due chiamate prolungano due volte, entro il tetto di 5 anni da oggi (`VALIDATION_ERROR` oltre). Un contratto annullato non si rinnova. Il rinnovo non chiude la pratica di rinnovo collegata.

```json
{"name":"renew_contract","arguments":{"contract_id":7,"months":24,"annual_fee":1800}}
```
