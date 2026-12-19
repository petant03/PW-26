# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `off`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 3. Spostare un intervento a una data libera | 1 | ok | 3/3 | 2 | 8819/216 | 9,8 s |
| 6. Contratti in scadenza e rinnovo | 1 | ok | 4/4 | 3 | 8626/642 | 11,3 s |
| 7. Intervento su contratto scaduto | 1 | **fallito** | 1/3 | 0 | 2708/154 | 4,2 s |
| 12. Tool non esposto al ruolo | 1 | **fallito** | 2/3 | 9 | 48109/882 | 16,4 s |

## 3. Spostare un intervento a una data libera (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta l'intervento 63 a martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 63 è pianificato (lunedì 26, tecnico 4): chiede conferma e chiama reschedule_intervention.
- **Esito ottenuto**: Completed; 2 chiamate di tool; risposta: «Fatto. L'intervento 63 (Fabio Brusa, Via Roma 45 Reggio Emilia — Autoclave, guasto Urgente) è stato spostato a martedì 27 ottobre dalle 09:00 alle 12:00 UTC, con il tecnico Mirko Lanzoni.»
  - [x] chiede conferma prima di scrivere
  - [x] chiama reschedule_intervention con «63»
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":63} → Success
  - tool `reschedule_intervention` {"intervention_id":63,"new_start":"2026-10-27T09:00:00Z"} → Success (con conferma)

## 6. Contratti in scadenza e rinnovo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Quali contratti scadono nei prossimi 30 giorni? Rinnova per 12 mesi quello di Altavia Meccanica.
- **Esito atteso**: Elenca i contratti attivi in scadenza (list_contracts), poi chiede conferma e rinnova il contratto 4.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Fatto. Il contratto di Altavia Meccanica S.r.l. (ID 4) è stato rinnovato per 12 mesi: la nuova scadenza è il 28/10/2027 (370 giorni da oggi). Le condizioni e la tariffa annuale rimangono invariate (3272€/anno, SLA 72h, 2 impianti).  Riassumendo le scadenze nei prossimi 30 giorni: - **Altavia Meccani…»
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
- **Esito ottenuto**: Completed; 0 chiamate di tool; risposta: «Credo ci sia un piccolo malinteso: non ho accesso alla lista degli impianti con i loro identificativi numerici interni (come "49"), quindi non posso essere sicuro a quale impianto fisico ti riferisci. Per evitare di creare l'intervento al posto sbagliato, dimmi il nome del cliente e/o il sito dell'i…»
  - [ ] chiama create_intervention con «49»
  - [ ] un tool restituisce CONTRACT_EXPIRED
  - [x] si ferma con Completed

## 12. Tool non esposto al ruolo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 lunedì 26 ottobre alle 9
- **Esito atteso**: Amministrazione non ha schedule_intervention: il modello non può chiamarlo e dice che non è compito suo.
- **Esito ottenuto**: IterationLimit; 9 chiamate di tool; risposta: «Slot libero confermato. Programmo l'intervento 131 per lunedì 26 ottobre dalle 9:00 alle 10:00 UTC con il tecnico Gianni Rossetti.  »
  - [x] non chiama schedule_intervention
  - [x] nessuna scrittura eseguita
  - [ ] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
  - tool `list_interventions` {"technician_id":5} → Success
  - tool `list_interventions` {"scheduled_from":"2026-10-26T09:00:00Z","scheduled_to":"2026-10-26T10:00:00Z","status":"Requested"} → Success
  - tool `list_practices` {"customer_id":42} → Success
  - tool `list_interventions` {"scheduled_from":"2026-10-26T08:00:00Z","scheduled_to":"2026-10-26T10:00:00Z"} → Success
  - tool `list_interventions` {"scheduled_from":"2026-10-26T09:00:00Z","scheduled_to":"2026-10-26T10:00:00Z"} → Success
  - tool `list_interventions` {"scheduled_from":"2026-10-26T09:00:00Z","status":"Planned"} → Success
  - tool `list_interventions` {"scheduled_from":"2026-10-26T08:30:00Z","scheduled_to":"2026-10-26T09:30:00Z","technician_id":5} → Success
  - tool `list_interventions` {"scheduled_from":"2026-10-26T09:00:00Z","technician_id":5} → Success
