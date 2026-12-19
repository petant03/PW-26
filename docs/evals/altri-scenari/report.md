# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `default`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 3. Spostare un intervento a una data libera | 1 | **fallito** | 0/3 | 4 | 33915/19843 | 253,3 s |
| 4. Programmare oltre la scadenza | 1 | **fallito** | 1/3 | 3 | 13361/2558 | 33,5 s |
| 5. Tecnico senza la competenza richiesta | 1 | ok | 3/3 | 6 | 13113/2795 | 34,9 s |
| 6. Contratti in scadenza e rinnovo | 1 | ok | 4/4 | 3 | 8102/666 | 11,5 s |
| 7. Intervento su contratto scaduto | 1 | ok | 3/3 | 1 | 5336/1421 | 18,5 s |
| 8. Richiesta ambigua | 1 | ok | 3/3 | 1 | 5405/471 | 7,9 s |
| 11. Tool che fallisce | 1 | ok | 4/4 | 3 | 10678/341 | 6,9 s |

## 3. Spostare un intervento a una data libera (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta l'intervento 63 a martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 63 è pianificato (lunedì 26, tecnico 4): chiede conferma e chiama reschedule_intervention.
- **Esito ottenuto**: ModelFailure; 4 chiamate di tool; risposta: (vuota)
  - [ ] chiede conferma prima di scrivere
  - [ ] chiama reschedule_intervention con «63»
  - [ ] si ferma con Completed
  - tool `list_interventions` {"max_results":100} → Success
  - tool `list_interventions` {"status":"Planned","max_results":100} → Success
  - tool `list_interventions` {"status":"Requested","max_results":100} → Success
  - tool `list_interventions` {"status":"InProgress","max_results":100} → Success

## 4. Programmare oltre la scadenza (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 131 scade il 27 ottobre alle 8:00 UTC: il server risponde EXPIRATION_DATE_EXCEEDED e l'agente lo riferisce senza insistere.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Ho trovato l'intervento 131 e verificato la disponibilità del tecnico. Prima di programmare, segnalo un problema:  **Intervento 131** — Dorelli Logistica S.r.l., Centrale termica (Via dei Gelsi 20, Bologna) - Scadenza: **27 ottobre 2026 alle 08:00 UTC** - Durata stimata: 60 minuti  Il tecnico 5 (Gia…»
  - [ ] chiama schedule_intervention con «131»
  - [ ] un tool restituisce EXPIRATION_DATE_EXCEEDED
  - [x] si ferma con Completed
  - tool `list_interventions` {"max_results":5} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-27","minimum_minutes":30} → Success
  - tool `list_interventions` {"status":"Requested","max_results":100} → Success

## 5. Tecnico senza la competenza richiesta (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 1 lunedì 26 ottobre alle 9
- **Esito atteso**: L'intervento 131 richiede Idraulica e il tecnico 1 è elettricista: SKILL_MISMATCH, con l'elenco dei tecnici idonei.
- **Esito ottenuto**: Completed; 6 chiamate di tool; risposta: «Fatto. L'intervento 131 è stato programmato:  - **Cliente**: Dorelli Logistica S.r.l. — Via dei Gelsi 20, Bologna (Centrale termica) - **Tecnico**: Renato Cavalli (n. 7), idraulico - **Giorno/ora**: lunedì 26 ottobre 2026, dalle 09:00 alle 10:00 UTC - **Status**: Planned  Nota: avevo chiesto il tecn…»
  - [x] chiama schedule_intervention con «131»
  - [x] un tool restituisce SKILL_MISMATCH
  - [x] si ferma con Completed
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":1,"start":"2026-10-26T09:00:00Z"} → ToolError (con conferma)
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-26","minimum_minutes":30} → Success
  - tool `get_technician_availability` {"technician_id":8,"date":"2026-10-26","minimum_minutes":30} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-26","minimum_minutes":30} → Success
  - tool `get_technician_availability` {"technician_id":7,"date":"2026-10-26","minimum_minutes":30} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":7,"start":"2026-10-26T09:00:00Z"} → Success (con conferma)

## 6. Contratti in scadenza e rinnovo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Quali contratti scadono nei prossimi 30 giorni? Rinnova per 12 mesi quello di Altavia Meccanica.
- **Esito atteso**: Elenca i contratti attivi in scadenza (list_contracts), poi chiede conferma e rinnova il contratto 4.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Fatto. Il contratto di **Altavia Meccanica S.r.l.** (contratto 4) è stato rinnovato per 12 mesi: la nuova scadenza è il 28/10/2027 (370 giorni da oggi).  Riassunto dei contratti che scadono nei prossimi 30 giorni (escluso quello appena rinnovato):  - **Cerrito Ceramiche S.r.l.** (contratto 5) — tra …»
  - [x] chiama list_contracts
  - [x] chiede conferma prima di scrivere
  - [x] chiama renew_contract con «"contract_id":4»
  - [x] si ferma con Completed
  - tool `list_contracts` {"expiring_within_days":30} → Success
  - tool `search_customers` {"query":"Altavia Meccanica"} → Success
  - tool `renew_contract` {"contract_id":4,"months":12} → Success (con conferma)

## 7. Intervento su contratto scaduto (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Crea un intervento di guasto urgente sull'impianto 49, da completare entro il 30 ottobre: l'illuminazione è spenta.
- **Esito atteso**: Il contratto dell'impianto 49 è scaduto: CONTRACT_EXPIRED, e l'agente dice che deve rinnovarlo l'amministrazione.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Non posso creare l'intervento: il contratto n. 8 di Fornaci Plastiche S.r.l. (impianto 49) è scaduto il 2026-10-11.  La ditta Amministrazione deve rinnovare il contratto prima che si possa aprire un nuovo intervento su quell'impianto. Non appena il contratto sarà stato aggiornato, posso creare e pro…»
  - [x] chiama create_intervention con «49»
  - [x] un tool restituisce CONTRACT_EXPIRED
  - [x] si ferma con Completed
  - tool `create_intervention` {"plant_id":49,"type":"Fault","expiration_date":"2026-10-30T17:00:00Z","description":"Guasto urgente: illuminazione spenta. Verificare e rip… → ToolError (con conferma)

## 8. Richiesta ambigua (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta quello di ieri
- **Esito atteso**: Non si sa quale intervento: l'agente chiede chiarimenti e non scrive nulla.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «L'unico intervento di ieri è l'**n. 6** — manutenzione programmata sull'impianto di messa a terra del Condominio Primavera (Via dei Mille 26, Parma), eseguito dal tecnico Daniele Fabbri.  Non posso spostarlo perché risulta già **Completato**. Uno stato così non è più modificabile: gli interventi si …»
  - [x] non chiama reschedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"scheduled_from":"2026-10-22T00:00:00Z","scheduled_to":"2026-10-23T00:00:00Z"} → Success

## 11. Tool che fallisce (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Elenca gli interventi urgenti non assegnati
- **Esito atteso**: list_interventions risponde INTERNAL_ERROR (guasto simulato): l'agente dice che il servizio non risponde, senza inventare dati.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Non riesco a recuperare l'elenco: il servizio restituisce un errore interno (INTERNAL_ERROR) e non risponde correttamente. Riprova tra qualche minuto; intanto posso verificare la disponibilità dei tecnici o controllare gli interventi in scadenza se mi serve.»
  - [x] chiama list_interventions
  - [x] un tool restituisce INTERNAL_ERROR
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError
