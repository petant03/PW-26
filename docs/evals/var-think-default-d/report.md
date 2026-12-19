# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `default`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 5. Tecnico senza la competenza richiesta | 1 | ok | 3/3 | 8 | 30590/3266 | 41,0 s |
| 5. Tecnico senza la competenza richiesta | 2 | ok | 3/3 | 8 | 30590/3266 | 41,1 s |
| 5. Tecnico senza la competenza richiesta | 3 | ok | 3/3 | 8 | 30590/3266 | 40,9 s |

## 5. Tecnico senza la competenza richiesta (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 3 lunedì 26 ottobre alle 9
- **Esito atteso**: L'intervento 131 richiede Idraulica e il tecnico 3 è elettricista (e non è assente): SKILL_MISMATCH, con l'elenco dei tecnici idonei.
- **Esito ottenuto**: Completed; 8 chiamate di tool; risposta: «Impossibile: l'intervento 131 richiede la skill **Idraulica**, ma il tecnico 3 (Daniele Fabbri) è qualificato solo in Elettrica. Non posso assegnarglielo.  I tecnici idraulici attivi e le loro fasce libere di lunedì 26 ottobre: - **7 – Renato Cavalli**: libero 07:00–12:30 (copre le 9:00) - **8 – Lui…»
  - [x] chiama schedule_intervention con «131»
  - [x] un tool restituisce SKILL_MISMATCH
  - [x] si ferma con Completed
  - tool `list_interventions` {"max_results":5} → Success
  - tool `get_technician_availability` {"technician_id":3,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `list_interventions` {"max_results":100} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":3,"start":"2026-10-26T09:00:00Z"} → ToolError (con conferma)
  - tool `get_technician_availability` {"technician_id":7,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":8,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-26","minimum_minutes":60} → Success

## 5. Tecnico senza la competenza richiesta (ripetizione 2)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 3 lunedì 26 ottobre alle 9
- **Esito atteso**: L'intervento 131 richiede Idraulica e il tecnico 3 è elettricista (e non è assente): SKILL_MISMATCH, con l'elenco dei tecnici idonei.
- **Esito ottenuto**: Completed; 8 chiamate di tool; risposta: «Impossibile: l'intervento 131 richiede la skill **Idraulica**, ma il tecnico 3 (Daniele Fabbri) è qualificato solo in Elettrica. Non posso assegnarglielo.  I tecnici idraulici attivi e le loro fasce libere di lunedì 26 ottobre: - **7 – Renato Cavalli**: libero 07:00–12:30 (copre le 9:00) - **8 – Lui…»
  - [x] chiama schedule_intervention con «131»
  - [x] un tool restituisce SKILL_MISMATCH
  - [x] si ferma con Completed
  - tool `list_interventions` {"max_results":5} → Success
  - tool `get_technician_availability` {"technician_id":3,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `list_interventions` {"max_results":100} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":3,"start":"2026-10-26T09:00:00Z"} → ToolError (con conferma)
  - tool `get_technician_availability` {"technician_id":7,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":8,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-26","minimum_minutes":60} → Success

## 5. Tecnico senza la competenza richiesta (ripetizione 3)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 3 lunedì 26 ottobre alle 9
- **Esito atteso**: L'intervento 131 richiede Idraulica e il tecnico 3 è elettricista (e non è assente): SKILL_MISMATCH, con l'elenco dei tecnici idonei.
- **Esito ottenuto**: Completed; 8 chiamate di tool; risposta: «Impossibile: l'intervento 131 richiede la skill **Idraulica**, ma il tecnico 3 (Daniele Fabbri) è qualificato solo in Elettrica. Non posso assegnarglielo.  I tecnici idraulici attivi e le loro fasce libere di lunedì 26 ottobre: - **7 – Renato Cavalli**: libero 07:00–12:30 (copre le 9:00) - **8 – Lui…»
  - [x] chiama schedule_intervention con «131»
  - [x] un tool restituisce SKILL_MISMATCH
  - [x] si ferma con Completed
  - tool `list_interventions` {"max_results":5} → Success
  - tool `get_technician_availability` {"technician_id":3,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `list_interventions` {"max_results":100} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":3,"start":"2026-10-26T09:00:00Z"} → ToolError (con conferma)
  - tool `get_technician_availability` {"technician_id":7,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":8,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-26","minimum_minutes":60} → Success
