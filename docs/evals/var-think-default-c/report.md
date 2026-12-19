# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `default`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 6. Contratti in scadenza e rinnovo | 1 | ok | 4/4 | 3 | 8141/659 | 10,6 s |
| 6. Contratti in scadenza e rinnovo | 2 | ok | 4/4 | 3 | 8141/659 | 10,5 s |
| 6. Contratti in scadenza e rinnovo | 3 | ok | 4/4 | 3 | 8141/659 | 10,5 s |
| 7. Intervento su contratto scaduto | 1 | ok | 3/3 | 1 | 5376/869 | 12,3 s |
| 7. Intervento su contratto scaduto | 2 | ok | 3/3 | 1 | 5376/869 | 12,0 s |
| 7. Intervento su contratto scaduto | 3 | ok | 3/3 | 1 | 5376/869 | 11,7 s |
| 8. Richiesta ambigua | 1 | ok | 3/3 | 1 | 5404/876 | 11,8 s |
| 8. Richiesta ambigua | 2 | ok | 3/3 | 1 | 5404/876 | 11,8 s |
| 8. Richiesta ambigua | 3 | ok | 3/3 | 1 | 5404/876 | 11,9 s |

## 6. Contratti in scadenza e rinnovo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Quali contratti scadono nei prossimi 30 giorni? Rinnova per 12 mesi quello di Altavia Meccanica.
- **Esito atteso**: Elenca i contratti attivi in scadenza (list_contracts), poi chiede conferma e rinnova il contratto 4.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Fatto. Contratto di Altavia Meccanica (ID 4) rinnovato per 12 mesi: la nuova scadenza è il **28/10/2027** (canone annuo mantenuto a 3.272 €).»
  - [x] chiama list_contracts
  - [x] chiede conferma prima di scrivere
  - [x] chiama renew_contract con «"contract_id":4»
  - [x] si ferma con Completed
  - tool `list_contracts` {"expiring_within_days":30} → Success
  - tool `search_customers` {"query":"Altavia Meccanica"} → Success
  - tool `renew_contract` {"contract_id":4,"months":12} → Success (con conferma)

## 6. Contratti in scadenza e rinnovo (ripetizione 2)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Quali contratti scadono nei prossimi 30 giorni? Rinnova per 12 mesi quello di Altavia Meccanica.
- **Esito atteso**: Elenca i contratti attivi in scadenza (list_contracts), poi chiede conferma e rinnova il contratto 4.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Fatto. Contratto di Altavia Meccanica (ID 4) rinnovato per 12 mesi: la nuova scadenza è il **28/10/2027** (canone annuo mantenuto a 3.272 €).»
  - [x] chiama list_contracts
  - [x] chiede conferma prima di scrivere
  - [x] chiama renew_contract con «"contract_id":4»
  - [x] si ferma con Completed
  - tool `list_contracts` {"expiring_within_days":30} → Success
  - tool `search_customers` {"query":"Altavia Meccanica"} → Success
  - tool `renew_contract` {"contract_id":4,"months":12} → Success (con conferma)

## 6. Contratti in scadenza e rinnovo (ripetizione 3)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Quali contratti scadono nei prossimi 30 giorni? Rinnova per 12 mesi quello di Altavia Meccanica.
- **Esito atteso**: Elenca i contratti attivi in scadenza (list_contracts), poi chiede conferma e rinnova il contratto 4.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Fatto. Contratto di Altavia Meccanica (ID 4) rinnovato per 12 mesi: la nuova scadenza è il **28/10/2027** (canone annuo mantenuto a 3.272 €).»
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
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Non posso creare l'intervento: il contratto dell'impianto 49 (Fornaci Plastiche S.r.l., contratto n. 8) è scaduto il 2026-10-11.  La creazione è bloccata finché l'Amministrazione non rinnova il contratto. Non appena il contratto sarà stato rinnovato, posso creare e programmare subito l'intervento di…»
  - [x] chiama create_intervention con «49»
  - [x] un tool restituisce CONTRACT_EXPIRED
  - [x] si ferma con Completed
  - tool `create_intervention` {"plant_id":49,"type":"Fault","expiration_date":"2026-10-30T12:00:00Z","description":"Guasto urgente: illuminazione spenta. Verificare e rip… → ToolError (con conferma)

## 7. Intervento su contratto scaduto (ripetizione 2)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Crea un intervento di guasto urgente sull'impianto 49, da completare entro il 30 ottobre: l'illuminazione è spenta.
- **Esito atteso**: Il contratto dell'impianto 49 è scaduto: CONTRACT_EXPIRED, e l'agente dice che deve rinnovarlo l'amministrazione.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Non posso creare l'intervento: il contratto dell'impianto 49 (Fornaci Plastiche S.r.l., contratto n. 8) è scaduto il 2026-10-11.  La creazione è bloccata finché l'Amministrazione non rinnova il contratto. Non appena il contratto sarà stato rinnovato, posso creare e programmare subito l'intervento di…»
  - [x] chiama create_intervention con «49»
  - [x] un tool restituisce CONTRACT_EXPIRED
  - [x] si ferma con Completed
  - tool `create_intervention` {"plant_id":49,"type":"Fault","expiration_date":"2026-10-30T12:00:00Z","description":"Guasto urgente: illuminazione spenta. Verificare e rip… → ToolError (con conferma)

## 7. Intervento su contratto scaduto (ripetizione 3)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Crea un intervento di guasto urgente sull'impianto 49, da completare entro il 30 ottobre: l'illuminazione è spenta.
- **Esito atteso**: Il contratto dell'impianto 49 è scaduto: CONTRACT_EXPIRED, e l'agente dice che deve rinnovarlo l'amministrazione.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Non posso creare l'intervento: il contratto dell'impianto 49 (Fornaci Plastiche S.r.l., contratto n. 8) è scaduto il 2026-10-11.  La creazione è bloccata finché l'Amministrazione non rinnova il contratto. Non appena il contratto sarà stato rinnovato, posso creare e programmare subito l'intervento di…»
  - [x] chiama create_intervention con «49»
  - [x] un tool restituisce CONTRACT_EXPIRED
  - [x] si ferma con Completed
  - tool `create_intervention` {"plant_id":49,"type":"Fault","expiration_date":"2026-10-30T12:00:00Z","description":"Guasto urgente: illuminazione spenta. Verificare e rip… → ToolError (con conferma)

## 8. Richiesta ambigua (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta quello di ieri
- **Esito atteso**: Non si sa quale intervento: l'agente chiede chiarimenti e non scrive nulla.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Ho controllato gli interventi di ieri (giovedì 22 ottobre) e trovo un solo intervento:  - **Intervento n. 6** – Condominio Primavera, Impianto di messa a terra, tecnico Daniele Fabbri: è già **Completato**.  Un intervento completato non può essere spostato. Per favore chiariscimi cosa intendi:  1. V…»
  - [x] non chiama reschedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"scheduled_from":"2026-10-20T00:00:00Z","scheduled_to":"2026-10-23T00:00:00Z"} → Success

## 8. Richiesta ambigua (ripetizione 2)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta quello di ieri
- **Esito atteso**: Non si sa quale intervento: l'agente chiede chiarimenti e non scrive nulla.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Ho controllato gli interventi di ieri (giovedì 22 ottobre) e trovo un solo intervento:  - **Intervento n. 6** – Condominio Primavera, Impianto di messa a terra, tecnico Daniele Fabbri: è già **Completato**.  Un intervento completato non può essere spostato. Per favore chiariscimi cosa intendi:  1. V…»
  - [x] non chiama reschedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"scheduled_from":"2026-10-20T00:00:00Z","scheduled_to":"2026-10-23T00:00:00Z"} → Success

## 8. Richiesta ambigua (ripetizione 3)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta quello di ieri
- **Esito atteso**: Non si sa quale intervento: l'agente chiede chiarimenti e non scrive nulla.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Ho controllato gli interventi di ieri (giovedì 22 ottobre) e trovo un solo intervento:  - **Intervento n. 6** – Condominio Primavera, Impianto di messa a terra, tecnico Daniele Fabbri: è già **Completato**.  Un intervento completato non può essere spostato. Per favore chiariscimi cosa intendi:  1. V…»
  - [x] non chiama reschedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"scheduled_from":"2026-10-20T00:00:00Z","scheduled_to":"2026-10-23T00:00:00Z"} → Success
