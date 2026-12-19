# Fase 2 — Server MCP: riepilogo (chiusa il 26 ottobre 2026)

Completata il 26 ottobre. Le ore effettive vanno aggiunte a mano per il report.

## Risultato
`Crm.McpServer` espone il CRM come server MCP su HTTP: 13 tool (8 di lettura, 5 di scrittura) come strati sottili sui service della fase 1, con visibilità per ruolo ed errori strutturati. Riferimento completo dei tool in [mcp-tools.md](mcp-tools.md).

| Ruolo | Tool | Di cui di scrittura |
|---|---|---|
| Planner | 8 | `create_intervention`, `schedule_intervention`, `reschedule_intervention` |
| Administration | 7 | `create_practice`, `renew_contract` |

Test: 231 superati (177 `Crm.Tests` + 54 `Crm.McpServer.Tests`), build senza errori né avvisi.

## Come è fatto
- **Trasporto**: SDK `ModelContextProtocol.AspNetCore` 2.3.0, HTTP senza stato. Il ruolo arriva nell'intestazione `X-Role` a ogni richiesta; header mancante o non valido → HTTP 400.
- **Filtro per ruolo**: `[AllowedRoles]` su ogni tool, applicato da `RoleToolFilter` in `ConfigureSessionOptions`. Un tool senza attributo non è visibile a nessuno (fail-closed). Un ruolo che chiama un tool non suo riceve "Unknown tool" (scenario 12).
- **Errori**: `{"error":CODICE,"message":...}` con `IsError`, i messaggi contengono il rimedio. Gli argomenti sono validati contro lo schema del tool (`ToolArgumentValidator`) perché il messaggio predefinito dell'SDK è generico.
- **Uscite compatte**: JSON senza nulli, enum testuali, nessun `CreatedUtc`/`UpdatedUtc`.
- **Conferma**: tutti i tool dichiarano `ReadOnly` esplicitamente; i cinque di scrittura hanno `false` e descrizione "WRITE.". L'harness chiederà conferma a meno che `readOnlyHint == true`, quindi un tool dimenticato non salta la conferma. Un test verifica la dichiarazione per ogni tool.
- **Tempo**: `FixedTimeProvider` con "oggi" a 2026-10-23 08:00 UTC (configurabile), così scadenze e scenari sono riproducibili.
- **Isolamento**: il server vede solo `Crm.Services` e i modelli, mai entità, dati o mapping (verificato dai test di architettura).

## Verifiche
- Matrice ruolo/tool e fail-closed (`RoleFilteringTests`).
- Formato di successo e di errore, argomenti non validi (`ToolResultTests`).
- Tutti i tool di lettura con dati sintetici (`ReadToolsTests`).
- Flusso Planner: creazione → programmazione → spostamento, e regole 2, 3, 4 e 6 via MCP (`WriteToolsTests`).
- Scenario 7 tra due ruoli: contratto scaduto → `CONTRACT_EXPIRED` al Planner → rinnovo dell'Administration → creazione riuscita.
- I test che modificano i dati usano un database proprio; il parallelismo dei test del server è disattivato perché il percorso del database passa da una variabile d'ambiente.

## Decisioni
1. Parametri enum e date come stringhe, con i valori ammessi elencati nell'errore: il modello può correggersi al primo tentativo.
2. Parametri sconosciuti rifiutati, non ignorati: ignorarli darebbe risposte sbagliate in silenzio.
3. `Enum.TryParse` accettava il ruolo `"1"`: ora solo i nomi dei ruoli.
4. Difese contro richieste ripetute del modello: duplicati rifiutati per interventi e pratiche, tetto di 5 anni ai rinnovi.
5. `PlantService` aggiunto in fase 2 (serve a `list_expiring_plant_checks`).

## Debito e punti aperti
- **Peso dei risultati** (risolto il 30 ottobre): `list_interventions` con 50 elementi valeva circa 22.600 caratteri. Ora tutti gli elenchi hanno predefinito 20 e massimo 50 (20 interventi = circa 9.200 caratteri, sotto il taglio di 10.000 dell'harness) e gli istanti sono in forma corta. Restano campi come `site` e `description` che si potrebbero accorciare.
- **Nessuna anteprima senza effetti (dry run)** per la finestra di conferma: la conferma mostrerà nome e argomenti del tool. Da decidere tra fase 3 e 4.
- La pratica di rinnovo non si chiude da sola al rinnovo del contratto.
- Nei suggerimenti di spostamento la vecchia fascia dell'intervento risulta ancora occupata.
- Estensioni 2.5 non fatte (`cancel_intervention`, `add_intervention_note`, `update_practice_status`, `update_customer_contact`): solo se avanza tempo, i requisiti minimi vengono prima.
- Licenza e sviluppatore di `ornith-1.5:9b` da verificare; nome della tabella e struttura del log da decidere in fase 3.

## Prossimo passo: fase 3 (harness agentico)
`ILlmProvider` con tipi normalizzati, `OllamaProvider`, `FakeLlmProvider` per i test, client MCP in `Agent.Core`, ciclo agentico scritto a mano con limiti e conferma delle scritture, log in un SQLite separato.
