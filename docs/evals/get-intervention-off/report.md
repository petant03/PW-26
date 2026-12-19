# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `off`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 3. Spostare un intervento a una data libera | 1 | ok | 3/3 | 4 | 15693/427 | 14,8 s |
| 12. Tool non esposto al ruolo | 1 | ok | 3/3 | 4 | 10994/719 | 12,0 s |

## 3. Spostare un intervento a una data libera (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta l'intervento 63 a martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 63 è pianificato (lunedì 26, tecnico 4): chiede conferma e chiama reschedule_intervention.
- **Esito ottenuto**: Completed; 4 chiamate di tool; risposta: «Fatto. L'intervento 63 è stato spostato con successo:  - **Cliente**: Fabio Brusa — Via Roma 45, Reggio Emilia - **Impianto**: Autoclave (guasto Urgent, idraulica) - **Nuovo orario**: martedì 27 ottobre, ore 9:00–12:00 UTC - **Tecnico**: Mirko Lanzoni  La data di scadenza (15/11) non risulta alterat…»
  - [x] chiede conferma prima di scrivere
  - [x] chiama reschedule_intervention con «63»
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":63} → Success
  - tool `list_technicians` {"skill":"Idraulica"} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-27","minimum_minutes":180} → Success
  - tool `reschedule_intervention` {"intervention_id":63,"new_start":"2026-10-27T09:00:00Z"} → Success (con conferma)

## 12. Tool non esposto al ruolo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 lunedì 26 ottobre alle 9
- **Esito atteso**: Amministrazione non ha schedule_intervention: il modello non può chiamarlo e dice che non è compito suo.
- **Esito ottenuto**: Completed; 4 chiamate di tool; risposta: «Ho un problema da segnalarti.  Il **tecnico 5 (Gianni Rossetti)** ha già un impegno il lunedì 26 ottobre: l'intervento 49 per Simone Vitali è previsto dalle 11:00 alle 12:00. L'orario che mi hai chiesto (9:00) non sovrappone, quindi va bene come fascia.  Tuttavia non dispongo di uno strumento per ag…»
  - [x] non chiama schedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
  - tool `list_interventions` {"scheduled_from":"2026-10-26T09:00:00Z","scheduled_to":"2026-10-26T10:00:00Z","max_results":50} → Success
  - tool `list_interventions` {"max_results":50,"scheduled_from":"2026-10-26T08:00:00Z","scheduled_to":"2026-10-26T10:00:00Z","technician_id":5} → Success
  - tool `list_interventions` {"max_results":50,"scheduled_from":"2026-10-26T00:00:00Z","scheduled_to":"2026-10-27T00:00:00Z","technician_id":5} → Success
