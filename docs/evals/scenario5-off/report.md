# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `off`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 5. Tecnico senza la competenza richiesta | 1 | ok | 3/3 | 3 | 10229/397 | 7,9 s |

## 5. Tecnico senza la competenza richiesta (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 3 lunedì 26 ottobre alle 9
- **Esito atteso**: L'intervento 131 richiede Idraulica e il tecnico 3 è elettricista (e non è assente): SKILL_MISMATCH, con l'elenco dei tecnici idonei.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «La programmazione non è stata eseguita. L'intervento 131 richiede la skill **Idraulica**, ma il tecnico 3 (Daniele Fabbri) non ha questa qualifica, quindi non può eseguirlo.  I tecnici attivi abilitati all'Idraulica sono: - Tecnico 5 — Gianni Rossetti - Tecnico 8 — Luisa Montanari - Tecnico 4 — Mirk…»
  - [x] chiama schedule_intervention con «131»
  - [x] un tool restituisce SKILL_MISMATCH
  - [x] si ferma con Completed
  - tool `list_interventions` {"max_results":5} → Success
  - tool `get_technician_availability` {"technician_id":3,"date":"2026-10-26","minimum_minutes":30} → Success
  - tool `schedule_intervention` {"intervention_id":131,"technician_id":3,"start":"2026-10-26T09:00:00Z"} → ToolError (con conferma)
