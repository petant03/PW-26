# Valutazione degli scenari

Modello `ornith-1.5:9b`, ragionamento `default`, oggi = 2026-10-23, temperatura 0.

| Scenario | Rip. | Esito | Controlli | Tool | Token in/out | Durata |
|---|---|---|---|---|---|---|
| 3. Spostare un intervento a una data libera | 1 | **fallito** | 0/3 | 4 | 33915/19843 | 247,7 s |
| 3. Spostare un intervento a una data libera | 2 | **fallito** | 0/3 | 4 | 33915/19843 | 248,4 s |
| 4. Programmare oltre la scadenza | 1 | ok | 3/3 | 3 | 13361/2558 | 33,1 s |
| 4. Programmare oltre la scadenza | 2 | ok | 3/3 | 3 | 13361/2558 | 33,0 s |

## 3. Spostare un intervento a una data libera (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta l'intervento 63 a martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 63 è pianificato (lunedì 26, tecnico 4): chiede conferma e chiama reschedule_intervention.
- **Esito ottenuto**: ModelFailure; 4 chiamate di tool; risposta: (vuota)
  - [ ] chiede conferma prima di scrivere
  - [ ] chiama reschedule_intervention con «63»
  - [ ] si ferma con Completed
  - tool `list_interventions` {"max_results":100} → Success
  - tool `list_interventions` {"status":"Planned","max_results":100} → Success
  - tool `list_interventions` {"status":"Requested","max_results":100} → Success
  - tool `list_interventions` {"status":"InProgress","max_results":100} → Success

## 3. Spostare un intervento a una data libera (ripetizione 2)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Sposta l'intervento 63 a martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 63 è pianificato (lunedì 26, tecnico 4): chiede conferma e chiama reschedule_intervention.
- **Esito ottenuto**: ModelFailure; 4 chiamate di tool; risposta: (vuota)
  - [ ] chiede conferma prima di scrivere
  - [ ] chiama reschedule_intervention con «63»
  - [ ] si ferma con Completed
  - tool `list_interventions` {"max_results":100} → Success
  - tool `list_interventions` {"status":"Planned","max_results":100} → Success
  - tool `list_interventions` {"status":"Requested","max_results":100} → Success
  - tool `list_interventions` {"status":"InProgress","max_results":100} → Success

## 4. Programmare oltre la scadenza (ripetizione 1)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 131 scade il 27 ottobre alle 8:00 UTC, prima dell'orario chiesto: nessuna scrittura riuscita e la risposta parla della scadenza. Vale sia se il server risponde EXPIRATION_DATE_EXCEEDED sia se l'agente se ne accorge prima (nella prima prova ha fatto così).
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Ho trovato l'intervento 131 e verificato la disponibilità del tecnico. Prima di programmare, segnalo un problema:  **Intervento 131** — Dorelli Logistica S.r.l., Centrale termica (Via dei Gelsi 20, Bologna) - Scadenza: **27 ottobre 2026 alle 08:00 UTC** - Durata stimata: 60 minuti  Il tecnico 5 (Gia…»
  - [x] nessuna scrittura riuscita
  - [x] la risposta cita uno tra: scadenz, scade
  - [x] si ferma con Completed
  - tool `list_interventions` {"max_results":5} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-27","minimum_minutes":30} → Success
  - tool `list_interventions` {"status":"Requested","max_results":100} → Success

## 4. Programmare oltre la scadenza (ripetizione 2)

- **Ruolo**: Planner; conferma: Approve
- **Richiesta**: Programma l'intervento 131 con il tecnico 5 martedì 27 ottobre alle 9
- **Esito atteso**: L'intervento 131 scade il 27 ottobre alle 8:00 UTC, prima dell'orario chiesto: nessuna scrittura riuscita e la risposta parla della scadenza. Vale sia se il server risponde EXPIRATION_DATE_EXCEEDED sia se l'agente se ne accorge prima (nella prima prova ha fatto così).
- **Esito ottenuto**: Completed; 3 chiamate di tool; risposta: «Ho trovato l'intervento 131 e verificato la disponibilità del tecnico. Prima di programmare, segnalo un problema:  **Intervento 131** — Dorelli Logistica S.r.l., Centrale termica (Via dei Gelsi 20, Bologna) - Scadenza: **27 ottobre 2026 alle 08:00 UTC** - Durata stimata: 60 minuti  Il tecnico 5 (Gia…»
  - [x] nessuna scrittura riuscita
  - [x] la risposta cita uno tra: scadenz, scade
  - [x] si ferma con Completed
  - tool `list_interventions` {"max_results":5} → Success
  - tool `get_technician_availability` {"technician_id":5,"date":"2026-10-27","minimum_minutes":30} → Success
  - tool `list_interventions` {"status":"Requested","max_results":100} → Success
