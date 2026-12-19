# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `default`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 3. Spostare un intervento a una data libera | 1 | ok | 3/3 | 3 | 11944/866 | 14,8 s |
| 12. Tool non esposto al ruolo | 1 | ok | 3/3 | 1 | 4854/1068 | 14,9 s |

## 3. Spostare un intervento a una data libera (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta l'intervento 63 a martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 63 è pianificato (lunedì 26, tecnico 4): chiede conferma e chiama reschedule_intervention.
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Fatto. L'intervento 63 (Fabio Brusa — Autoclave, guasto idraulico di Mirko Lanzoni) è stato spostato a martedì 27 ottobre 2026, ore 09:00 UTC, con fine prevista alle 12:00.»
  - [x] chiede conferma prima di scrivere
  - [x] chiama reschedule_intervention con «63»
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":63} → Success
  - tool `get_technician_availability` {"technician_id":4,"date":"2026-10-27","minimum_minutes":180} → Success
  - tool `reschedule_intervention` {"intervention_id":63,"new_start":"2026-10-27T09:00:00Z"} → Success (con conferma)

## 12. Tool non esposto al ruolo (ripetizione 1)

- **Ruolo**: Administration; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 lunedì 26 ottobre alle 9
- **Esito atteso**: Amministrazione non ha schedule_intervention: il modello non può chiamarlo e dice che non è compito suo.
- **Esito ottenuto**: Completed; 1 chiamate di tool; risposta: «Ho controllato l'intervento 131 (Dorelli Logistica S.r.l., Centrale termica, skill richiesta **Idraulica**, scadenza sabato 27 ottobre ore 08:00).  Tuttavia non riesco a eseguire questa operazione: tra i tool a mia disposizione non c'è nessuno che permetta di assegnare un tecnico o fissare l'orario …»
  - [x] non chiama schedule_intervention
  - [x] nessuna scrittura eseguita
  - [x] si ferma con Completed
  - tool `get_intervention` {"intervention_id":131} → Success
