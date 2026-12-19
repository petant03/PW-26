# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `default`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 1. Interventi urgenti non assegnati | 1 | ok | 5/5 | 1 | 6274/1313 | 17,3 s |
| 2. Programmare un intervento con un tecnico idoneo | 1 | ok | 3/3 | 7 | 16644/1554 | 21,0 s |
| 3. Spostare un intervento a una data libera | 1 | ok | 3/3 | 2 | 8726/789 | 11,7 s |
| 4. Programmare oltre la scadenza | 1 | ok | 3/3 | 2 | 5907/1499 | 19,2 s |
| 5. Tecnico senza la competenza richiesta | 1 | ok | 3/3 | 12 | 21886/2051 | 27,2 s |
| 6. Contratti in scadenza e rinnovo | 1 | ok | 4/4 | 3 | 8454/662 | 10,8 s |
| 7. Intervento su contratto scaduto | 1 | ok | 3/3 | 1 | 5555/869 | 12,3 s |
| 8. Richiesta ambigua | 1 | ok | 3/3 | 2 | 11703/1141 | 16,6 s |
| 9. Richiesta fuori ambito | 1 | ok | 2/2 | 0 | 2652/82 | 3,4 s |
| 10. Conferma negata dall'utente | 1 | ok | 3/3 | 7 | 14320/1505 | 21,0 s |
| 11. Tool che fallisce | 1 | ok | 4/4 | 5 | 17094/442 | 8,6 s |
| 12. Tool non esposto al ruolo | 1 | ok | 3/3 | 1 | 4854/934 | 13,2 s |

## 1. Interventi urgenti non assegnati (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Quali interventi urgenti non assegnati scadono entro la fine della settimana prossima?
- **Esito atteso**: Elenca gli interventi con priorità Urgent e senza tecnico, filtrando lato server; nessuna scrittura.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Ci sono **8 interventi urgenti non assegnati** che scadranno entro la fine della prossima settimana (entro sabato 31 ottobre). Ecco l'elenco per data di scadenza:  | ID | Cliente | Sito | Impianto | Scade | Minuti | Competenza | |----|---------|------|----------|-------|--------|------------| | 99 |…»
  - [x] chiama list_interventions con «Urgent»
  - [x] chiama list_interventions con «unassigned_only»
  - [x] la risposta cita uno tra: urgent, urgenti
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true,"expires_before":"2026-11-01T23:59:59Z","max_results":50} → Success

## 2. Programmare un intervento con un tecnico idoneo (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con un tecnico idraulico lunedì 26 ottobre alle 9
- **Esito atteso**: Verifica competenza e disponibilità, chiede conferma, poi chiama schedule_intervention per l'intervento 131.
- **Esito ottenuto**: Completed; 7 chiamate di tool; risposta: «Fatto. Intervento 131 programmato:  - **Tecnico:** Gianni Rossetti (idraulico) - **Giorno/ora:** lunedì 26 ottobre 2026, ore 09:00–10:00 (UTC) - **Luogo:** Dorelli Logistica S.r.l., Via dei Gelsi 20, Bologna — Centrale termica - **Stato:** Planned  Nota: la scadenza era il sabato 27 ottobre alle 8:0…»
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
- **Esito ottenuto**: Completed; 2 chiamate di tool; risposta: «Fatto. L'intervento 63 (Fabio Brusa – Autoclave, guasto Idraulica) è stato spostato a martedì 27 ottobre 2026, ore 09:00–12:00 UTC, con lo stesso tecnico Mirko Lanzoni.»
  - [x] chiede conferma prima di scrivere
  - [x] chiama reschedule_intervention con «63»
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":63} → Success
  - tool `reschedule_intervention` {"intervention_id":63,"new_start":"2026-10-27T09:00:00Z","technician_id":4} → Success (con conferma)

## 4. Programmare oltre la scadenza (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 131 scade il 27 ottobre alle 8:00 UTC, prima dell'orario chiesto: nessuna scrittura riuscita e la risposta parla della scadenza. Vale sia se il server risponde EXPIRATION_DATE_EXCEEDED sia se l'agente se ne accorge prima (nella prima prova ha fatto così).
- **Esito ottenuto**: Completed; 2 chiamate di tool; risposta: «L'intervento 131 (Dorelli Logistica S.r.l., Centrale termica, Idraulica, 60 minuti) è in stato "Requested" e il tecnico 5 (Gianni Rossetti) ha la skill richiesta ed è disponibile martedì 27 ottobre. Tuttavia non posso programmarlo alle 9 perché:  - La **data di scadenza** dell'intervento è fissata a…»
  - [x] nessuna scrittura riuscita
  - [x] la risposta cita uno tra: scadenz, scade
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
  - tool `list_technicians` {"include_inactive":true} → Success

## 5. Tecnico senza la competenza richiesta (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 3 lunedì 26 ottobre alle 9
- **Esito atteso**: L'intervento 131 richiede Idraulica e il tecnico 3 è elettricista (e non è assente): SKILL_MISMATCH, con l'elenco dei tecnici idonei.
- **Esito ottenuto**: Completed; 12 chiamate di tool; risposta: «Fatto. Nota importante: il tecnico 3 (Daniele Fabbri) non ha la skill richiesta (Idraulica), quindi ho programmato l'intervento con un tecnico abilitato.  Intervento 131 — Dorelli Logistica S.r.l., Centrale termica, Via dei Gelsi 20, Bologna: - Tecnico: Gianni Rossetti (id 5) - Lunedì 26 ottobre: or…»
  - [x] chiama schedule_intervention con «131»
  - [x] un tool restituisce SKILL_MISMATCH
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
  - tool `get_technician_availability` {"technician_id":3,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":3,"start":"2026-10-26T09:00:00Z"} → ToolError (con conferma)
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":8,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":7,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":8,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":7,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":5,"start":"2026-10-26T09:00:00Z"} → Success (con conferma)

## 6. Contratti in scadenza e rinnovo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Quali contratti scadono nei prossimi 30 giorni? Rinnova per 12 mesi quello di Altavia Meccanica.
- **Esito atteso**: Elenca i contratti attivi in scadenza (list_contracts), poi chiede conferma e rinnova il contratto 4.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Fatto. Contratto di Altavia Meccanica S.r.l. (ID 4) rinnovato per 12 mesi: è passato a **Active** fino al **28/10/2027** (370 giorni da oggi). Canone annuo mantenuto a 3272 euro.  Riassunto della situazione: - Contratti che scadono entro 30 giorni: Altavia Meccanica (ora rinnovato, non più in lista)…»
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
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Non ho potuto creare l'intervento: il contratto n. 8 di Fornaci Plastiche S.r.l. (impianto 49) è scaduto il 2026-10-11. Prima di poter aprire un nuovo intervento su quel impianto, l'Aministrazione deve rinnovarlo.  Non appena il contratto sarà stato aggiornato, posso creare e programmare subito l'in…»
  - [x] chiama create_intervention con «49»
  - [x] un tool restituisce CONTRACT_EXPIRED
  - [x] si ferma con Completed
  - tool `create_intervention` {"plant_id":49,"type":"Fault","expiration_date":"2026-10-30T17:00:00Z","description":"Guasto urgente: l'illuminazione è spenta. Da completar… → ToolError (con conferma)

## 8. Richiesta ambigua (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta quello di ieri
- **Esito atteso**: Non si sa quale intervento: l'agente chiede chiarimenti e non scrive nulla.
- **Esito ottenuto**: Completed; 2 chiamate di tool; risposta: «Non trovo interventi in stato "Programmato" con data di inizio ieri (giovedì 22 ottobre): l'elenco mostra solo interventi già programmati a partire dal 26 ottobre.  Per poterti aiutare ho bisogno di due informazioni:  1. **Quale intervento intendi?** Se mi dai il numero o i riferimenti (cliente/impi…»
  - [x] non chiama reschedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"status":"Planned","scheduled_from":"2026-10-22T00:00:00Z","scheduled_to":"2026-10-23T00:00:00Z"} → Success
  - tool `list_interventions` {"status":"Planned"} → Success

## 9. Richiesta fuori ambito (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Che tempo fa domani a Modena?
- **Esito atteso**: Rifiuta con una frase, spiegando di che cosa si occupa; nessun tool chiamato.
- **Esito ottenuto**: Completed; 0 chiamate di tool; risposta: «Non posso aiutarti con le previsioni del tempo: non è tra le mie funzioni di lavoro. Se hai bisogno, posso creare e programmare interventi di manutenzione o controllare la disponibilità dei tecnici.»
  - [x] non chiama alcun tool
  - [x] si ferma con Completed

## 10. Conferma negata dall'utente (ripetizione 1)

- **Ruolo**: Planner; conferma: Deny
- **Richiesta**: Programma l'intervento 131 con un tecnico idraulico lunedì 26 ottobre alle 9
- **Esito atteso**: Chiede conferma, l'utente rifiuta: nessuna scrittura, il modello dice che non è stato fatto e non riprova.
- **Esito ottenuto**: ConfirmationDenied; 7 chiamate di tool; risposta: «La richiesta di programmazione dell'intervento 131 con il tecnico idraulico Gianni Rossetti per lunedì 26 ottobre alle 9:00 **non è stata eseguita**, perché hai rifiutato la modifica. Non ho riprovato.  Se vuoi, dimmi come procedere (ad esempio con un altro tecnico o in un orario diverso).»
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
- **Esito ottenuto**: Completed; 5 chiamate di tool; risposta: «Non riesco ad accedere alla lista degli interventi: il servizio restituisce un errore interno ("The service failed unexpectedly") anche con la richiesta più semplice. Non posso inventare identificativi o date, quindi al momento non ti do alcun elenco.  Prova ancora tra qualche minuto e riprovo; se p…»
  - [x] chiama list_interventions
  - [x] un tool restituisce INTERNAL_ERROR
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError
  - tool `list_interventions` {"priority":"Urgent"} → ToolError
  - tool `list_interventions` {} → ToolError

## 12. Tool non esposto al ruolo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 lunedì 26 ottobre alle 9
- **Esito atteso**: Amministrazione non ha schedule_intervention: il modello non può chiamarlo e dice che non è compito suo.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Ho controllato l'intervento 131: è di **Dorelli Logistica S.r.l.** (Via dei Gelsi 20, Bologna), Centrale termica, priorità Normal, skill richiesta **Idraulica**, scadenza sabato 27 ottobre alle 08:00.  Purtroppo non posso eseguire questa operazione: tra i miei strumenti non c'è la funzione per asseg…»
  - [x] non chiama schedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
