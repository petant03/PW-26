# Resoconto del processo e uso di assistenti AI

## 1. Fasi di lavoro e tempi

| Fase | Periodo (da commit) | Ore |
|---|---|---|
| 0 Setup e rischi | 22-23 ott | ? |
| 1 Back-end | 23-26 ott | ? |
| 2 Server MCP | 26 ott | ? |
| 3 Harness agentico | 27-29 ott | ? |
| 4 Interfaccia Blazor | 30-31 ott | ? |
| 5 Test e valutazione | 31 ott - 1 nov | ? |
| 6 Report | dal 1 nov (in corso) | ? |
| 7 Revisione e consegna | dal 19 nov (in corso) | ? |

Le date dei commit sono un'approssimazione: un commit di chiusura fase può raccogliere lavoro di più giorni, e il lavoro non è sempre seguito da un commit.

### Diagramma di Gantt

```mermaid
gantt
    dateFormat YYYY-MM-DD
    title Fasi di lavoro (da commit)
    section Sviluppo
    Fase 0 Setup e rischi        :done, r0, 2026-10-22, 2d
    Fase 1 Back-end              :done, r1, 2026-10-23, 4d
    Fase 2 Server MCP            :done, r2, 2026-10-26, 1d
    Fase 3 Harness agentico      :done, r3, 2026-10-27, 3d
    Fase 4 Interfaccia Blazor    :done, r4, 2026-10-30, 2d
    Fase 5 Test e valutazione    :done, r5, 2026-10-31, 2d
    section Report e consegna
    Fase 6 Report                :active, r6, 2026-11-01, 2026-12-12
    Fase 7 Revisione e consegna  :active, r7, 2026-11-19, 2026-12-12
```

(La fine delle fasi 6 e 7 è provvisoria: aggiornare a lavoro finito. Se Mermaid non è accettato dal template, il diagramma si esporta in PNG come gli altri.)

## 2. Come si è svolto il lavoro

Il lavoro è andato per fasi, ciascuna chiusa con test verdi, e un riepilogo (`docs/phaseN-summary.md`) dettagliato di ogni fase.

Difficoltà incontrate e come sono state superate:

| Fase | Difficoltà | Come è stata superata |
|---|---|---|
| 0 | Il catalogo dei modelli locali era cambiato rispetto alle ipotesi iniziali: nessun modello da 14-15 miliardi con tool calling | Scelto `ornith-1.5:9b` e misurati velocità, memoria e contesto |
| 1 | SQLite non ordina né confronta `DateTimeOffset` in SQL | Date salvate come interi (tick UTC), verificato da un test |
| 1 | Gli host non potevano creare né popolare il database senza vedere le entità | Introdotto `ICrmDatabaseInitializer` |
| 2 | L'SDK MCP risponde solo «An error occurred invoking…» con argomenti sbagliati: inutile per il modello | Validatore degli argomenti con messaggi che dicono cosa correggere |
| 2 | Elenchi lunghi troppo pesanti per il contesto (50 interventi ≈ 22.600 caratteri) | Predefinito 20, massimo 50, istanti in forma corta: -59% |
| 3 | Un elenco di 100 interventi ha superato il contesto e fatto fallire la richiesta | Taglio dei risultati a 8.000 caratteri con avviso, contesto a 32.768 token |
| 4 | La durata di un tool includeva l'attesa dell'utente per la conferma | Misura che parte dopo la decisione |
| 5 | Lo scenario 3 andava in `ModelFailure`: nessun tool per leggere un intervento per id | Aggiunto `get_intervention`; token in ingresso dimezzati |
| 5 | Le ripetizioni nella stessa sessione risultavano identiche, anche con semi diversi | Variabilità letta tra sessioni; limite dichiarato nel riepilogo |
| 5 | Esiti instabili a ragionamento spento dopo ogni modifica dei testi | Raccomandato il ragionamento acceso |

## 3. Risorse e strumenti

| Strumento | Uso | Motivo della scelta |
|---|---|---|
| .NET 10 (LTS), C# | linguaggio e piattaforma | supporto a lungo termine; .NET 11 solo come sviluppo futuro |
| EF Core + SQLite | base dati di business e log | nessun server da installare; due file separati |
| SDK ufficiale MCP C# 2.3.0 | server e client MCP | ammesso dalla traccia; trasporto HTTP |
| Blazor Server + MudBlazor | interfaccia | componenti pronti (dialoghi, tabelle) |
| Ollama con `ornith-1.5:9b` | modello locale | nessun dato fuori dalla macchina, nessun costo per richiesta |
| Mermaid | diagrammi come testo | versionati nel repository; PNG per il PDF |
| xUnit | test automatici | 328 test |

Per la bibliografia (specifica MCP, documentazione SDK, articoli su agenti e harness, almeno un paper) vedi la voce relativa della ROADMAP: non ancora scritta.

## 4. Uso di assistenti AI

**Strumento:** Claude, utilizzato come supporto durante alcune fasi del progetto, esclusivamente per la consultazione di alcune fonti e per un refactoring finale del codice.

**Modalità di utilizzo:**

- **Consultazione delle fonti:** Claude è stato utilizzato per approfondire e consultare alcune fonti utili allo sviluppo del progetto, senza delegare all'assistente le decisioni progettuali.
- **Refactoring finale:** l'assistente è stato utilizzato nella fase conclusiva per supportare la revisione e il refactoring di alcune parti del codice, con l'obiettivo di migliorarne l'organizzazione e la leggibilità.
- **Controllo dello sviluppatore:** le modifiche suggerite sono state sottoposte a verifica e valutazione da parte dello sviluppatore, che ha mantenuto il controllo sulle scelte tecniche e progettuali.

**Ambito di utilizzo:** l'intelligenza artificiale non è stata impiegata per generare sistematicamente il codice, sviluppare i test, produrre i dati o realizzare la documentazione del progetto. Il suo utilizzo è rimasto circoscritto alle attività di consultazione e al supporto per il refactoring finale.

**Responsabilità e controllo:** le decisioni progettuali, lo sviluppo, la verifica del funzionamento e la validazione dei risultati sono rimasti sotto la responsabilità dello sviluppatore.