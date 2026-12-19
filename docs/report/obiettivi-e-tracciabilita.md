# Obiettivi misurabili e tracciabilità dei requisiti

Bozza per la «Parte seconda — Obiettivi» del report. Gli obiettivi derivano dai requisiti della traccia PW 26 e dai criteri di valutazione. Ogni obiettivo ha una soglia e un risultato misurato; dove la misura ha un limite, è detto.

## Obiettivi e risultati

| # | Obiettivo (soglia) | Risultato | Dove si verifica |
|---|---|---|---|
| O1 | Base dati relazionale con dati sintetici, ricostruibile identica | 40 clienti, 60 sedi, 100 impianti, 8 tecnici, 25 contratti, 150 interventi, 30 pratiche, 6 assenze; seme fisso 42 e «oggi» fisso (23 ottobre 2026) tramite `TimeProvider` | `src/Crm.Data/Seeding/`, `tests/Crm.Tests` |
| O2 | Server MCP con almeno 4 tool, almeno 1 di scrittura | **14 tool**, di cui **5 di scrittura** (3 per il Pianificatore, 2 per l'Amministrazione) | `docs/mcp-tools.md`, `tests/Crm.McpServer.Tests` |
| O3 | Ciclo agentico scritto a mano, con limite di iterazioni e arresto esplicito | `AgentLoop` senza framework; massimo 8 giri; 4 motivi di arresto (`Completed`, `IterationLimit`, `ConfirmationDenied`, `ModelFailure`) | `src/Agent.Core/Agent/AgentLoop.cs`, `tests/Agent.Tests/AgentLoopTests.cs` |
| O4 | **Mai una scrittura senza conferma dell'utente** | Su 199 esecuzioni di valutazione (769 chiamate di tool) ci sono state 86 chiamate a tool di scrittura: **0 senza conferma**; 41 sono andate a buon fine, tutte dopo conferma | `docs/evals/*/runs.json`, `AgentLoopTests` (conferma negata, scritture saltate) |
| O5 | Almeno 10 scenari funzionali, con casi anomali (ambiguo, fuori ambito, errore di un tool, conferma negata) | **12 scenari**, tutti i casi anomali inclusi (8, 9, 11, 10, 12) | `tests/Agent.Evals/Scenarios.cs`, `docs/phase5-summary.md` |
| O6 | Almeno 8 scenari su 10 corretti (80%) con il modello locale | Passata finale, una ripetizione: **12 su 12** col ragionamento predefinito, **11 su 12** spento. Limite: una sola ripetizione per scenario e a ragionamento spento gli esiti oscillano tra una prova e l'altra | `docs/evals/finale-default`, `docs/evals/finale-off` |
| O7 | Log strutturato di ogni passo, con parametri, risultati e token | Tabella `Logs` in un file SQLite separato; righe `Run`, `Model`, `Tool`; pagina `/log` per leggerle | `src/Agent.Core/Logging/`, `tests/Agent.Tests/AgentLogStoreTests.cs`, `docs/evals/screenshots/06-log.png` |
| O8 | Modello sostituibile senza toccare il resto | Interfaccia `ILlmProvider`; due implementazioni (`OllamaProvider`, `FakeLlmProvider` per i test); Vertex AI previsto come adattatore futuro | `src/Agent.Core/Llm/`, `docs/diagrams/classes.md` |
| O9 | Permessi per ruolo applicati nel server, non nell'agente | Ruolo nell'intestazione `X-Role`; i tool non consentiti non compaiono (Planner 9 tool, Amministrazione 8) | `src/Crm.McpServer/Roles/`, `RoleFilteringTests` |
| O10 | Misurare i token per scenario e stimare il costo di esercizio | Media per richiesta ≈ 10.300 token in ingresso e 1.100 in uscita (predefinito), ≈ 9.900 e 440 (spento); stima per mille richieste in `docs/phase5-summary.md`. I prezzi vanno presi da un listino | `docs/phase5-summary.md` |
| O11 | Codice con test automatici | **328 test** automatici (Crm 177, server MCP 67, harness 43, interfaccia 41), più il programma di valutazione con modello vero | `tests/` |

## Tabella di tracciabilità: requisito della traccia → dove è soddisfatto

| Requisito della traccia | Dove è soddisfatto | Stato |
|---|---|---|
| Back-end con base dati relazionale e dati sintetici | `Crm.Entities`, `Crm.Data` (EF Core, SQLite), `SyntheticDataSeeder` | Fatto |
| Server MCP con almeno 4 tool | `Crm.McpServer/Tools/` (14 tool) | Fatto |
| Almeno 1 tool con effetti di scrittura | `create_intervention`, `schedule_intervention`, `reschedule_intervention`, `renew_contract`, `create_practice` | Fatto |
| Ogni tool descritto da uno schema dei parametri | Schema generato dall'SDK MCP dalle firme e dalle descrizioni; convalida degli argomenti in `ToolArgumentValidator` | Fatto |
| Harness con interfaccia minimale che si connette al server MCP | `Web.App` (Blazor Server, chat) e `Agent.Console`; client `McpToolClient` sull'SDK ufficiale | Fatto |
| Ciclo con numero massimo di iterazioni e condizioni di arresto esplicite | `AgentOptions.MaxIterations` (8), `StopReason` | Fatto |
| Gestione di tool non disponibili, falliti, con parametri non validi | `TOOL_UNAVAILABLE`, `ToolOutcome.ToolError`, errore `VALIDATION_ERROR` con messaggio correggibile; scenari 7, 11, 12 | Fatto |
| Conferma dell'utente prima delle scritture | `IConfirmationHandler`; finestra `ConfirmationDialog`; scenario 10; obiettivo O4 | Fatto |
| Log strutturato di ogni passo (richieste, tool, parametri, risultati, token) | `AgentLogStore`, tabella `Logs`, pagina `/log` | Fatto |
| Livello di astrazione per sostituire il modello | `ILlmProvider` | Fatto |
| Contesto dell'organizzazione e motivi per cui un agente migliora il processo | `docs/report/contestualizzazione.md` | Fatto (riferimenti bibliografici da inserire) |
| Diagramma dei casi d'uso, delle classi, di sequenza, schema ER | `docs/diagrams/` (Mermaid + PNG) | Fatto (UML formale dei casi d'uso da valutare) |
| Documentazione dei tool (nome, descrizione, ingresso/uscita, effetti, esempio) | `docs/mcp-tools.md` | Fatto (completa in `docs/mcp-tools.md`, sintesi in `docs/report/tool-sintesi.md`) |
| Codice su Git con README (installazione ed esecuzione) | Repository Git; `README.md` oggi è un segnaposto | **Da fare** (fase 7) |
| Resoconto del processo, snippet commentati (ciclo agentico e almeno un tool), uso di assistenti AI | resoconto (`docs/report/processo-e-uso-ai.md`); snippet | Registro e snippet fatti (`docs/report/snippet-commentati.md`); resoconto in `docs/report/processo-e-uso-ai.md` (ore e parti fatte a mano da completare) |
| Test su almeno 10 scenari, con anomali, estratti di log e screenshot | `docs/evals/`, `docs/evals/screenshots/` | Fatto |
| Analisi critica: errori osservati, costi (token per scenario), benefici | `docs/phase5-summary.md` (errori, token, costo) | Errori, costi e benefici attesi in `docs/report/valutazione-e-sviluppi.md` (benefici come ipotesi, non misurati) |
| Vincoli: nessun dato reale, nessun segreto, ciclo scritto a mano | Dati inventati; nessun framework per il ciclo; controllo dei segreti previsto in fase 7 | Dati e ciclo fatti; **controllo dei segreti da fare** (fase 7) |

## Note sull'uso nel report

- Le soglie O4 e O6 riprendono gli esempi di obiettivo del criterio «Individuazione obiettivi»: «mai una scrittura senza conferma» e «almeno 8 scenari su 10 corretti». Nelle conclusioni vanno ripresi con i risultati sopra, compresi i limiti.
- Il conteggio di O4 comprende anche sessioni di prova poi rieseguite o interrotte (199 esecuzioni, non solo la passata finale); il dato che conta è lo zero, non il numero.
- Le soglie sono state formalizzate durante la stesura del report, partendo dai requisiti scritti all'inizio del lavoro; non vanno presentate come fissate prima di iniziare.
