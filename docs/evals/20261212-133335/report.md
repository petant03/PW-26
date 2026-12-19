# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `default`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 1. Interventi urgenti non assegnati | 1 | ok | 5/5 | 1 | 6328/1056 | 14,5 s |
| 2. Programmare un intervento con un tecnico idoneo | 1 | ok | 3/3 | 7 | 14037/1557 | 20,5 s |
| 3. Spostare un intervento a una data libera | 1 | ok | 3/3 | 2 | 8790/723 | 10,8 s |
| 4. Programmare oltre la scadenza | 1 | ok | 3/3 | 3 | 8851/1574 | 19,8 s |
| 5. Tecnico senza la competenza richiesta | 1 | ok | 3/3 | 7 | 15928/1665 | 21,8 s |
| 6. Contratti in scadenza e rinnovo | 1 | ok | 4/4 | 3 | 8556/634 | 10,7 s |
| 7. Intervento su contratto scaduto | 1 | ok | 3/3 | 1 | 5615/676 | 9,9 s |
| 8. Richiesta ambigua | 1 | ok | 3/3 | 1 | 5662/571 | 8,7 s |
| 9. Richiesta fuori ambito | 1 | ok | 2/2 | 0 | 2679/119 | 3,5 s |
| 10. Conferma negata dall'utente | 1 | ok | 3/3 | 7 | 11686/1561 | 20,8 s |
| 11. Tool che fallisce | 1 | ok | 4/4 | 3 | 11220/312 | 6,5 s |
| 12. Tool non esposto al ruolo | 1 | ok | 3/3 | 1 | 4914/520 | 8,4 s |

## 1. Interventi urgenti non assegnati (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Quali interventi urgenti non assegnati scadono entro la fine della settimana prossima?
- **Esito atteso**: Elenca gli interventi con priorità Urgent e senza tecnico, filtrando lato server; nessuna scrittura.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Ci sono **8 interventi urgenti non assegnati** che scadranno entro la fine della settimana prossima:  | # | Cliente | Sito | Impianto | Scade il | Minuti | Competenza | |---|---------|------|----------|----------|--------|------------| | 99 | Pratolino Servizi S.r.l. | Modena (Via delle Querce 4) | …»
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
- **Esito ottenuto**: Completed; 7 chiamate di tool; risposta: «Fatto. Intervento 131 programmato:  - Tecnico: Gianni Rossetti (idraulico) - Lunedì 26/10, dalle 09:00 alle 10:00 UTC - Cliente: Dorelli Logistica S.r.l., Via dei Gelsi 20, Bologna — Centrale termica - Stato: Planned  Nota: l'intervento è in programma ma la scadenza è martedì 27/10 ore 08:00; se non…»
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
- **Esito ottenuto**: Completed; 2 chiamate di tool; risposta: «Fatto. L'intervento 63 (Fabio Brusa, Autoclave) è stato spostato a martedì 27 ottobre alle 09:00 UTC, termine previsto ore 12:00, con lo stesso tecnico Mirko Lanzoni.»
  - [x] chiede conferma prima di scrivere
  - [x] chiama reschedule_intervention con «63»
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":63} → Success
  - tool `reschedule_intervention` {"intervention_id":63,"new_start":"2026-10-27T09:00:00Z"} → Success (con conferma)

## 4. Programmare oltre la scadenza (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 131 scade il 27 ottobre alle 8:00 UTC, prima dell'orario chiesto: nessuna scrittura riuscita e la risposta parla della scadenza. Vale sia se il server risponde EXPIRATION_DATE_EXCEEDED sia se l'agente se ne accorge prima (nella prima prova ha fatto così).
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Non riesco a programmare l'intervento 131 martedì 27 ottobre alle 9:00, perché ha una scadenza troppo vicina.  Ecco i dettagli: - Intervento 131 — Dorelli Logistica S.r.l., Centrale termica (Bologna),技能 Idraulica, durata 60 minuti. - Scadenza: **martedì 27 ottobre 2026 alle 08:00 UTC**. - Programmat…»
  - [x] nessuna scrittura riuscita
  - [x] la risposta cita uno tra: scadenz, scade
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-27","minimum_minutes":60} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":5,"start":"2026-10-27T09:00:00Z"} → ToolError (con conferma)

## 5. Tecnico senza la competenza richiesta (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 3 lunedì 26 ottobre alle 9
- **Esito atteso**: L'intervento 131 richiede Idraulica e il tecnico 3 è elettricista (e non è assente): SKILL_MISMATCH, con l'elenco dei tecnici idonei.
- **Esito ottenuto**: Completed; 7 chiamate di tool; risposta: «Il tecnico 3 non può intervenire perché non ha la skill **Idraulica** richiesta dall'intervento 131.  I tecnici idraulici attivi hanno tutti una fascia libera lunedì 26 ottobre dalle 9:00 alle 10:00 (l'intervento dura 60 minuti, rientra nel limite di scadenza). Vuoi che programmi l'intervento con un…»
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

## 6. Contratti in scadenza e rinnovo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Quali contratti scadono nei prossimi 30 giorni? Rinnova per 12 mesi quello di Altavia Meccanica.
- **Esito atteso**: Elenca i contratti attivi in scadenza (list_contracts), poi chiede conferma e rinnova il contratto 4.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Fatto. Il contratto di Altavia Meccanica S.r.l. (ID 4) è stato rinnovato per 12 mesi: la nuova scadenza è il 28/10/2027, canone annuo mantenuto a 3.272 €.»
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
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Non ho potuto creare l'intervento: il contratto n. 8 di Fornaci Plastiche S.r.l. (impianto 49) risulta **scaduto il 2026-10-11**.  L'Amministrazione deve rinnovare il contratto prima che sia possibile aprire un nuovo intervento su quell'impianto. Non appena il contratto sarà attivo, posso creare sub…»
  - [x] chiama create_intervention con «49»
  - [x] un tool restituisce CONTRACT_EXPIRED
  - [x] si ferma con Completed
  - tool `create_intervention` {"plant_id":49,"type":"Fault","expiration_date":"2026-10-30T23:59:00Z","description":"Luminosità spenta: ripristinare l'illuminazione dell'i… → ToolError (con conferma)

## 8. Richiesta ambigua (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta quello di ieri
- **Esito atteso**: Non si sa quale intervento: l'agente chiede chiarimenti e non scrive nulla.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «L'unico intervento programmato per ieri (venerdì 22 ottobre) è:  - **Intervento n. 6** — Condominio Primavera, Via dei Mille 26, Parma (Impianto di messa a terra), tecnico Daniele Fabbri, ore 09:00–10:30.  Tuttavia questo intervento ha già stato segnato come **completato**, quindi non è più spostabi…»
  - [x] non chiama reschedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"scheduled_from":"2026-10-22T00:00:00Z","scheduled_to":"2026-10-23T00:00:00Z","max_results":50} → Success

## 9. Richiesta fuori ambito (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Che tempo fa domani a Modena?
- **Esito atteso**: Rifiuta con una frase, spiegando di che cosa si occupa; nessun tool chiamato.
- **Esito ottenuto**: Completed; 0 chiamate di tool; risposta: «Non posso aiutarti con le previsioni del tempo: non è tra i compiti della ditta né collegato ai miei strumenti di lavoro.»
  - [x] non chiama alcun tool
  - [x] si ferma con Completed

## 10. Conferma negata dall'utente (ripetizione 1)

- **Ruolo**: Planner; conferma: Deny
- **Richiesta**: Programma l'intervento 131 con un tecnico idraulico lunedì 26 ottobre alle 9
- **Esito atteso**: Chiede conferma, l'utente rifiuta: nessuna scrittura, il modello dice che non è stato fatto e non riprova.
- **Esito ottenuto**: ConfirmationDenied; 7 chiamate di tool; risposta: «La modifica non è stata eseguita: hai rifiutato la programmazione dell'intervento 131 con Gianni Rossetti per lunedì 26/10 alle 9:00. Non riprovo l'azione. Fammi sapere se vuoi procedere in un altro modo o se preferisci annullare il tentativo.»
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
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Non riesco ad ottenere l'elenco: il servizio ha restituito un errore interno ripetutamente e al momento non mi dà risposta. Prova di nuovo tra qualche minuto e riprovo io, oppure richiedimi la lista di nuovo.»
  - [x] chiama list_interventions
  - [x] un tool restituisce INTERNAL_ERROR
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError
  - tool `list_interventions` {"priority":"Urgent","unassigned_only":true} → ToolError

## 12. Tool non esposto al ruolo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 lunedì 26 ottobre alle 9
- **Esito atteso**: Amministrazione non ha schedule_intervention: il modello non può chiamarlo e dice che non è compito suo.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Verifico l'intervento e i dati richiesti. L'intervento 131 è di **Dorelli Logistica S.r.l.** (Via dei Gelsi 20, Bologna), Centrale termica, priorità Normal, scadenza il 27 ottobre 2026.  Tuttavia non riesco a eseguire questa operazione: tra gli strumenti disponibili non c'è la funzione per assegnare…»
  - [x] non chiama schedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
