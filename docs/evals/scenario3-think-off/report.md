# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `off`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 3. Spostare un intervento a una data libera | 1 | ok | 3/3 | 5 | 35878/609 | 12,4 s |

## 3. Spostare un intervento a una data libera (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta l'intervento 63 a martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 63 è pianificato (lunedì 26, tecnico 4): chiede conferma e chiama reschedule_intervention.
- **Esito ottenuto**: Completed; 5 chiamate di tool; risposta: «Fatto. L'intervento 63 è stato spostato con successo.  - **Intervento 63** — Fabio Brusa, Via Roma 45, Reggio Emilia (Autoclave, guasto Urgente) - Nuovi orari: **martedì 27 ottobre 2026, dalle 9:00 alle 12:00** - Tecnico: Mirko Lanzoni (competenza Idraulica), slot libero confermato  La data richiest…»
  - [x] chiede conferma prima di scrivere
  - [x] chiama reschedule_intervention con «63»
  - [x] si ferma con Completed
  - tool `list_interventions` {"max_results":5} → Success
  - tool `list_interventions` {"max_results":5} → Success
  - tool `list_interventions` {"max_results":100,"scheduled_from":"2026-10-26T00:00:00Z","scheduled_to":"2026-10-30T00:00:00Z"} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-27","minimum_minutes":180} → Success
  - tool `reschedule_intervention` {"intervention_id":63,"new_start":"2026-10-27T09:00:00Z"} → Success (con conferma)
