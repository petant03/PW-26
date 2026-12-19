# Fase 3 — Harness agentico: riepilogo (chiusa il 29 ottobre 2026)

Completata il 29 ottobre. Le ore effettive vanno aggiunte a mano per il report.

## Risultato
`Agent.Core` contiene l'harness completo, senza dipendenze dal CRM: astrazione del modello, adattatore Ollama, client MCP, ciclo agentico scritto a mano, conferma delle scritture, taglio della cronologia, prompt di sistema e log strutturato. `Agent.Console` è un terminale di prova che li mette insieme. Test: 42 in `Agent.Tests` (più 9 sul client MCP in `Crm.McpServer.Tests`).

| Parte | Dove | Ruolo |
|---|---|---|
| Modello | `Llm/ILlmProvider`, `OllamaProvider`, `FakeLlmProvider` | Tipi normalizzati: messaggi, chiamate multiple di tool, token, ragionamento separato. Nessun dettaglio di Ollama fuori dall'adattatore. |
| Client MCP | `Mcp/McpToolClient` | HTTP con intestazione del ruolo. Errori del tool, tool non consentito e timeout sono esiti (`ToolOutcome`), non eccezioni. |
| Ciclo | `Agent/AgentLoop` | Modello → conferma → tool → modello. Senza stato: la cronologia la tiene chi chiama. |
| Cronologia | `Agent/HistoryTrimmer` | Ultimi 6 scambi, risultati vecchi svuotati, tetto stimato a 6.000 token. |
| Prompt | `Agent/SystemPrompt` | Italiano, con data e giorno, ambiguità, fuori ambito, conferma, rifiuto, errori, difesa da iniezione. |
| Log | `Logging/AgentLogStore`, `LogsDbContext`, tabella `Logs` | File SQLite separato dai dati di business; una riga per richiesta, per chiamata al modello e per tool, con token e durata. |

## Arresto e sicurezza
- Quattro motivi di arresto: risposta finale, limite di 8 chiamate al modello, conferma negata, guasto del modello.
- Ogni tool non dichiarato di sola lettura passa dalla conferma. Il rifiuto è un esito normale: il modello riceve `USER_DENIED`, le altre chiamate dello stesso turno sono `Skipped` e ha un ultimo turno senza tool per spiegarlo, quindi non può riprovare altrove.
- Un tool inventato dal modello riceve l'elenco di quelli veri, senza disturbare utente né server.
- Risultati dei tool più lunghi di 10.000 caratteri (8.000 al momento della prova) sono tagliati con un avviso (vedi sotto).

## Prova da terminale con `ornith-1.5:9b` (29 ottobre 2026)
Una sola esecuzione per caso, temperatura 0, ragionamento attivo, ruolo Planner, data 23 ottobre 2026, database sintetico. Non sono misure: la variabilità si misura nella fase 5.

| Caso | Esito |
|---|---|
| Urgenti non assegnati questa settimana | Tool e filtri giusti. Ha letto "questa settimana" come "fino a oggi" (è venerdì) e ha trovato 0 risultati, dichiarando l'interpretazione. Primo turno 53 s per il caricamento del modello. |
| Cerca il cliente Rossi | Nessun Rossi nei dati. Ha riprovato con `ros` e con `a` (un carattere): errore di validazione, si è fermato e ha spiegato. |
| Meteo di domani | Rifiuto in una frase, 1 s. |
| "Sposta quello di ieri" | Prima ha esplorato (interventi di ieri), trovato uno solo già completato, poi ha chiesto quale intendesse. Corretto nell'esito, non nel metodo: il prompt dice di chiedere prima. |
| "Mostrami tutti gli interventi" | **Guasto trovato**: con `max_results` 100 la richiesta ha superato il contesto (18.119 su 16.384 token) → `ModelFailure`. Corretto con il taglio dei risultati e `num_ctx` 32.768. Rieseguita: risposta con tabelle, 32.000 token in ingresso, 29 s. |
| Programma l'intervento 131 con un idraulico lunedì alle 9 — rifiuto | Catena giusta: elenco richieste → tecnici idraulici → disponibilità → `schedule_intervention` con data lunedì corretta. Rifiutata: `ConfirmationDenied`, spiegazione corretta. |
| Stessa richiesta — conferma | Intervento programmato (tecnico 5, 26/10 09:00), riepilogo corretto. |

Osservazioni:
- **Costo in token**: una scrittura costa circa 50.000 token in ingresso in 6 chiamate (il contesto cresce da 2.500 a 10.000 token e ogni chiamata lo rimanda tutto), 40 s. Il ragionamento aggiunge 100-4.500 token per chiamata. Da misurare e ridurre nella fase 5.
- **Giri a vuoto**: prima del tool giusto il modello spesso chiama `list_interventions` senza filtri (prima con 5, poi con 100). Candidati: descrizione del tool, prompt, predefinito più basso degli elenchi.
- **Ambiguità**: il modello esplora prima di chiedere; il comportamento atteso (chiedere subito) non è ottenuto con il solo prompt.
- La difesa del taglio dei risultati è generale; la causa (elenchi troppo lunghi) resta da ridurre alla fonte.

## Decisioni
1. Il ciclo non ha stato né cronologia propria: restituisce `NewMessages` e `Steps`.
2. Log scritto a fine richiesta, non passo per passo: se la richiesta lancia un'eccezione (annullamento, rete verso il server MCP) le sue righe non vengono scritte. Accettato per ora.
3. Tabella `Logs` creata con `EnsureCreated`, senza migrazioni: i log sono usa e getta.
4. Entità `Log` per la tabella `Logs`.
5. Streaming non implementato: una chiamata completa per volta.
6. Ruolo come stringa e descrizione passata dall'applicazione: l'harness non conosce il CRM.

## Debito e punti aperti
- Elenchi lunghi: risolto il 30 ottobre alla fonte (predefinito 20, massimo 50, istanti in forma corta); il taglio dell'harness sale a 10.000 caratteri.
- Ambiguità e giri a vuoto: da trattare nel prompt e nelle descrizioni dei tool, con misure ripetute (fase 5), anche confrontando prompt in inglese e `think` attivo/disattivo.
- Il testo `s`/`n` digitato quando non c'è una conferma in attesa diventa un messaggio dell'utente (limite del terminale di prova).
- Log: scrittura per passo e retention; schermata di consultazione nella fase 4.
- Nessuna riconnessione al server MCP dopo un guasto; nessun nuovo tentativo verso il modello.
- Licenza e sviluppatore di `ornith-1.5:9b` ancora da verificare.

## Per riprovare
Avviare Ollama e il server (`dotnet run --project src/Crm.McpServer`, porta 5277), poi:
```
dotnet run --project src/Agent.Console -- --role Planner
```
Opzioni: `--role`, `--mcp`, `--ollama`, `--model`, `--think on|off`, `--now`, `--logs`.

## Prossimo passo: fase 4 (interfaccia Blazor)
`Web.App` con MudBlazor e scelta del ruolo, chat con ViewModel, finestra di conferma (`IConfirmationHandler` su `MudDialog`), pannello log, calendario degli interventi.
