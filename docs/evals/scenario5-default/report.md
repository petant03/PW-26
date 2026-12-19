# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `default`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 5. Tecnico senza la competenza richiesta | 1 | ok | 3/3 | 8 | 30612/3641 | 47,7 s |

## 5. Tecnico senza la competenza richiesta (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 3 lunedì 26 ottobre alle 9
- **Esito atteso**: L'intervento 131 richiede Idraulica e il tecnico 3 è elettricista (e non è assente): SKILL_MISMATCH, con l'elenco dei tecnici idonei.
- **Esito ottenuto**: Completed; 8 chiamate di tool; risposta: «Non posso programmare l'intervento 131 con il tecnico 3: lui **non possiede la skill Idraulica** richiesta da questo intervento. Il tecnico 3 è comunque libero lunedì 26 ottobre dalle 7:00 alle 16:00, ma non può eseguire lavori idraulici.  I tecnici idraulici qualificati sono liberi lunedì 26 ottobr…»
  - [x] chiama schedule_intervention con «131»
  - [x] un tool restituisce SKILL_MISMATCH
  - [x] si ferma con Completed
  - tool `list_interventions` {"max_results":5} → Success
  - tool `get_technician_availability` {"technician_id":3,"date":"2026-10-26","minimum_minutes":15} → Success
  - tool `list_interventions` {"max_results":100} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":3,"start":"2026-10-26T09:00:00Z"} → ToolError (con conferma)
  - tool `get_technician_availability` {"technician_id":7,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":8,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-26","minimum_minutes":60} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-26","minimum_minutes":60} → Success
