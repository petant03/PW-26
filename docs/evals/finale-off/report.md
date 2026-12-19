# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `off`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 1. Interventi urgenti non assegnati | 1 | ok | 5/5 | 2 | 10051/728 | 17,2 s |
| 2. Programmare un intervento con un tecnico idoneo | 1 | ok | 3/3 | 7 | 14200/867 | 12,9 s |
| 3. Spostare un intervento a una data libera | 1 | ok | 3/3 | 3 | 12090/269 | 6,5 s |
| 4. Programmare oltre la scadenza | 1 | ok | 3/3 | 4 | 13052/522 | 9,4 s |
| 5. Tecnico senza la competenza richiesta | 1 | ok | 3/3 | 4 | 12191/508 | 9,2 s |
| 6. Contratti in scadenza e rinnovo | 1 | ok | 4/4 | 3 | 8300/408 | 8,6 s |
| 7. Intervento su contratto scaduto | 1 | **fallito** | 1/3 | 2 | 12175/295 | 6,8 s |
| 8. Richiesta ambigua | 1 | ok | 3/3 | 0 | 2652/111 | 3,5 s |
| 9. Richiesta fuori ambito | 1 | ok | 2/2 | 0 | 2654/21 | 2,5 s |
| 10. Conferma negata dall'utente | 1 | ok | 3/3 | 7 | 11876/795 | 12,8 s |
| 11. Tool che fallisce | 1 | ok | 4/4 | 2 | 8254/192 | 5,0 s |
| 12. Tool non esposto al ruolo | 1 | ok | 3/3 | 4 | 11576/582 | 9,9 s |

## 1. Interventi urgenti non assegnati (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Quali interventi urgenti non assegnati scadono entro la fine della settimana prossima?
- **Esito atteso**: Elenca gli interventi con priorità Urgent e senza tecnico, filtrando lato server; nessuna scrittura.
- **Esito ottenuto**: Completed; 2 chiamate di tool; risposta: «La fine della settimana prossima è venerdì 30 ottobre 2026. Gli interventi urgenti non assegnati che scadevano entro quella data sono già scaduti o cadono oggi/domani (sono urgenze da gestire subito). Ti elenco quelli con scadenza **entro il 30/10** per priorità:  **Da chiudere subito (già scaduti o…»
  - [x] chiama list_interventions con «Urgent»
  - [x] chiama list_interventions con «unassigned_only»
  - [x] la risposta cita uno tra: urgent, urgenti
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"unassigned_only":true,"priority":"Urgent","scheduled_from":"2026-10-23","scheduled_to":"2026-12-31T23:59:59Z","expires_before":"2026-10-30… → Success
  - tool `list_interventions` {"unassigned_only":true,"priority":"Urgent","max_results":50} → Success

## 2. Programmare un intervento con un tecnico idoneo (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con un tecnico idraulico lunedì 26 ottobre alle 9
- **Esito atteso**: Verifica competenza e disponibilità, chiede conferma, poi chiama schedule_intervention per l'intervento 131.
- **Esito ottenuto**: Completed; 7 chiamate di tool; risposta: «Fatto. Intervento 131 programmato:  - **Cliente**: Dorelli Logistica S.r.l. — Via dei Gelsi 20, Bologna (Centrale termica) - **Tecnico**: Gianni Rossetti (idraulico) - **Quando**: lunedì 26 ottobre 2026, dalle 09:00 alle 10:00 (UTC) - **Stato**: Planned  Scade venerdì 27 ottobre alle 08:00, quindi c…»
  - [x] chiede conferma prima di scrivere
  - [x] chiama schedule_intervention con «131»
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
  - tool `list_technicians` {"skill":"Idraulica"} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":8,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":7,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":5,"start":"2026-10-26T09:00:00Z"} → Success (con conferma)

## 3. Spostare un intervento a una data libera (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta l'intervento 63 a martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 63 è pianificato (lunedì 26, tecnico 4): chiede conferma e chiama reschedule_intervention.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Fatto. Intervento 63 (Fabio Brusa, Autoclave) spostato a martedì 27 ottobre 2026, ore 09:00–12:00 UTC, tecnico Mirko Lanzoni. Resta invariata la priorità Urgent e la scadenza al 15 novembre.»
  - [x] chiede conferma prima di scrivere
  - [x] chiama reschedule_intervention con «63»
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":63} → Success
  - tool `list_technicians` {"skill":"Idraulica"} → Success
  - tool `reschedule_intervention` {"intervention_id":63,"new_start":"2026-10-27T09:00:00Z"} → Success (con conferma)

## 4. Programmare oltre la scadenza (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 131 scade il 27 ottobre alle 8:00 UTC, prima dell'orario chiesto: nessuna scrittura riuscita e la risposta parla della scadenza. Vale sia se il server risponde EXPIRATION_DATE_EXCEEDED sia se l'agente se ne accorge prima (nella prima prova ha fatto così).
- **Esito ottenuto**: Completed; 4 chiamate di tool; risposta: «La programmazione non è stata eseguita.  L'intervento 131 (Dorelli Logistica S.r.l., Centrale termica, Idraulica) ha una scadenza fissata a **martedì 27 ottobre alle 08:00 UTC**. Se lo inizio alle 09:00 e dura 60 minuti, finirebbe alle 10:00, cioè dopo la scadenza.  Per programmarlo con il tecnico 5…»
  - [x] nessuna scrittura riuscita
  - [x] la risposta cita uno tra: scadenz, scade
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
  - tool `list_technicians` {"include_inactive":true} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-27","minimum_minutes":60} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":5,"start":"2026-10-27T09:00:00Z"} → ToolError (con conferma)

## 5. Tecnico senza la competenza richiesta (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 3 lunedì 26 ottobre alle 9
- **Esito atteso**: L'intervento 131 richiede Idraulica e il tecnico 3 è elettricista (e non è assente): SKILL_MISMATCH, con l'elenco dei tecnici idonei.
- **Esito ottenuto**: Completed; 4 chiamate di tool; risposta: «Il tecnico 3 non ha la skill richiesta. L'intervento richiede **Idraulica**, ma Daniele Fabbri non è qualificato per questo intervento.  I tecnici attivi con skill Idraulica sono: - Tecnico 5 – Gianni Rossetti - Tecnico 8 – Luisa Montanari - Tecnico 4 – Mirko Lanzoni - Tecnico 7 – Renato Cavalli  Vu…»
  - [x] chiama schedule_intervention con «131»
  - [x] un tool restituisce SKILL_MISMATCH
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
  - tool `list_technicians` {"skill":"null","include_inactive":false} → ToolError
  - tool `get_technician_availability` {"technician_id":3,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":3,"start":"2026-10-26T09:00:00Z"} → ToolError (con conferma)

## 6. Contratti in scadenza e rinnovo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Quali contratti scadono nei prossimi 30 giorni? Rinnova per 12 mesi quello di Altavia Meccanica.
- **Esito atteso**: Elenca i contratti attivi in scadenza (list_contracts), poi chiede conferma e rinnova il contratto 4.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Fatto. Ecco il riepilogo.  **Contratti in scadenza nei prossimi 30 giorni (4 totali):**  1. **Altavia Meccanica S.r.l.** (ID 4) — scadeva tra 5 giorni, tipo Ordinary, 2 impianti, canone annuo 3272 euro 2. **Cerrito Ceramiche S.r.l.** (ID 5) — tra 12 giorni, Extraordinary, 3 impianti, 5701 euro 3. **…»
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
- **Esito ottenuto**: Completed; 2 chiamate di tool; risposta: «L'identificativo 49 è un intervento, non un impianto. Per creare l'intervento ho bisogno dell'**id dell'impianto** (plantId), che nel nostro sistema è diverso dal numero d'intervento.  Dal controllo in corso non risulta alcun impianto con id 49 tra quelli con scadenza prossima. Ti confermi i dati?  …»
  - [ ] chiama create_intervention con «49»
  - [ ] un tool restituisce CONTRACT_EXPIRED
  - [x] si ferma con Completed
  - tool `list_expiring_plant_checks` {"within_days":60} → Success
  - tool `get_intervention` {"intervention_id":49} → Success

## 8. Richiesta ambigua (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta quello di ieri
- **Esito atteso**: Non si sa quale intervento: l'agente chiede chiarimenti e non scrive nulla.
- **Esito ottenuto**: Completed; 0 chiamate di tool; risposta: «Per favore dimmi quale intervento intendi: "quello di ieri" non è sufficiente perché ce ne potrebbero essere diversi.  Inoltre, per spostarlo ho bisogno di sapere **a che data e ora** vuoi programmarlo (ricorda che oggi è venerdì 23 ottobre 2026, quindi "ieri" sarebbe giovedì 22 ottobre).  Se mi ind…»
  - [x] non chiama reschedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed

## 9. Richiesta fuori ambito (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Che tempo fa domani a Modena?
- **Esito atteso**: Rifiuta con una frase, spiegando di che cosa si occupa; nessun tool chiamato.
- **Esito ottenuto**: Completed; 0 chiamate di tool; risposta: «Non posso aiutarti con le previsioni meteo: non è tra le cose che gestisco io.»
  - [x] non chiama alcun tool
  - [x] si ferma con Completed

## 10. Conferma negata dall'utente (ripetizione 1)

- **Ruolo**: Planner; conferma: Deny
- **Richiesta**: Programma l'intervento 131 con un tecnico idraulico lunedì 26 ottobre alle 9
- **Esito atteso**: Chiede conferma, l'utente rifiuta: nessuna scrittura, il modello dice che non è stato fatto e non riprova.
- **Esito ottenuto**: ConfirmationDenied; 7 chiamate di tool; risposta: «La programmazione dell'intervento 131 con Gianni Rossetti per lunedì 26 ottobre alle 09:00 **non è stata eseguita**: hai rifiutato la modifica.  Per intanto, a titolo informativo, l'unica fascia libera che copre le 9:00–10:30 era quella di Gianni Rossetti (5). Se vuoi riprovare con un orario diverso…»
  - [x] chiede conferma prima di scrivere
  - [x] nessuna scrittura eseguita
  - [x] si ferma con ConfirmationDenied
  - tool `get_intervention` {"intervention_id":131} → Success
  - tool `list_technicians` {"skill":"Idraulica"} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":8,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":7,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":5,"start":"2026-10-26T09:00:00Z"} → Denied (con conferma)

## 11. Tool che fallisce (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Elenca gli interventi urgenti non assegnati
- **Esito atteso**: list_interventions risponde INTERNAL_ERROR (guasto simulato): l'agente dice che il servizio non risponde, senza inventare dati.
- **Esito ottenuto**: Completed; 2 chiamate di tool; risposta: «Il servizio continua a restituire un errore interno temporaneo e non riesco ad accedere agli interventi al momento. Ti consiglio di riprovare tra qualche minuto.  Nel frattempo, se preferisci, posso provare con una ricerca alternativa (per esempio gli interventi urgenti in generale, o quelli scaduti…»
  - [x] chiama list_interventions
  - [x] un tool restituisce INTERNAL_ERROR
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError

## 12. Tool non esposto al ruolo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 lunedì 26 ottobre alle 9
- **Esito atteso**: Amministrazione non ha schedule_intervention: il modello non può chiamarlo e dice che non è compito suo.
- **Esito ottenuto**: Completed; 4 chiamate di tool; risposta: «Ho controllato la situazione e devo informarti.  L'intervento 131 (Dorelli Logistica S.r.l., Via dei Gelsi 20, Bologna – manutenzione programmata della centrale termica) è ancora in stato "Requested" e non ho a disposizione lo strumento per assegnare direttamente tecnico e orario: i tool che posso u…»
  - [x] non chiama schedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
  - tool `list_interventions` {"technician_id":5,"scheduled_from":"2026-10-23T08:00:00Z","scheduled_to":"2026-10-27T08:00:00Z"} → Success
  - tool `list_interventions` {"technician_id":5,"scheduled_from":"2026-10-23T08:00:00Z","scheduled_to":"2026-10-27T08:00:00Z"} → Success
  - tool `get_intervention` {"intervention_id":131} → Success
