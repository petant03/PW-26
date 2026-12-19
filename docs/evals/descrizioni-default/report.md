# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `default`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 3. Spostare un intervento a una data libera | 1 | ok | 3/3 | 2 | 8790/723 | 11,7 s |
| 6. Contratti in scadenza e rinnovo | 1 | ok | 4/4 | 3 | 8556/634 | 11,4 s |
| 7. Intervento su contratto scaduto | 1 | ok | 3/3 | 1 | 5615/676 | 10,7 s |
| 12. Tool non esposto al ruolo | 1 | ok | 3/3 | 1 | 4914/697 | 10,5 s |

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

## 12. Tool non esposto al ruolo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 lunedì 26 ottobre alle 9
- **Esito atteso**: Amministrazione non ha schedule_intervention: il modello non può chiamarlo e dice che non è compito suo.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Verifico l'intervento: si tratta del n. 131 per **Dorelli Logistica S.r.l.** (Via dei Gelsi 20, Bologna), Centrale termica, priorità Normal, skill richiesta Idraulica, scadenza il 27 ottobre 2026.  Tuttavia non riesco a eseguire questa operazione: tra gli strumenti a mia disposizione non c'è la funz…»
  - [x] non chiama schedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
