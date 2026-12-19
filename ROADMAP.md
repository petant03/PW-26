# Roadmap — Project Work PW 26

Avanzamento delle fasi. Si spunta una casella solo quando la voce è finita e verificata (build e test verdi dove applicabile). Consegna: entro metà gennaio 2027.

Legenda: `[x]` fatto · `[ ]` da fare

---

## Fase 0 — Setup e verifica dei rischi
- [x] Repository, `.gitignore`, `README.md` iniziale
- [x] Soluzione `FieldServiceAgent.slnx` con 9 progetti in `src/` e 3 in `tests/` e relativi riferimenti
- [x] Prova di `DisableTransitiveProjectReferences` negli host
- [x] Prova SDK MCP C# su .NET 10 (server HTTP, client, filtro per ruolo)
- [x] Test di tool calling con Ollama (`ornith-1.5:9b`), velocità, VRAM, contesto
- [ ] Configurazione user-secrets (da fare quando servirà il primo segreto)
- [ ] Verificare licenza e sviluppatore di `ornith-1.5:9b`
- [x] Risultati riportati (`docs/phase0-findings.md`)

## Fase 1 — Back-end
### 1.1 Fondamenta
- [x] `Crm.Shared`: `UserRole`, `DateRange` (con `Overlaps`), enum di dominio, test
- [x] `Crm.Entities`: `BaseIdEntity` e le 11 entità
- [x] `Crm.Models`: `BaseIdModel`, DTO, tipo di risultato, codici di errore
- [x] `Crm.Mapping`: `ToModel()` / `ToEntity()` per ogni coppia
### 1.2 Dati
- [x] `Crm.Data`: `DbContext`, configurazioni EF (`ToTable`, indici, relazioni)
- [x] Interceptor dei campi di audit con `TimeProvider`
- [x] Prima migrazione e creazione del database SQLite
- [x] Generatore dei dati sintetici (seme e data di riferimento fissi)
- [x] Volumi: ~40 clienti, 60 sedi, 100 impianti, 8 tecnici, 150 interventi, 25 contratti, assenze
### 1.3 Service e regole di business
- [x] `AddCrmServices()` e struttura dei service
- [x] `CustomerService`
- [x] `TechnicianService` (competenze, disponibilità)
- [x] `InterventionService` (stati, programmazione, spostamento)
- [x] `ContractService` (scadenze, rinnovo)
- [x] `PracticeService`
- [x] Regola 1: nessuna sovrapposizione del tecnico
- [x] Regola 2: competenza richiesta
- [x] Regola 3: orario di lavoro e assenze
- [x] Regola 4: non oltre `ExpirationDate`
- [x] Regola 5: contratto scaduto
- [x] Regola 6: intervento completato o annullato non spostabile
### 1.4 Test e chiusura
- [x] Test dei service per ogni regola (`Crm.Tests`)
- [x] Verifica che gli host non vedano entità, data e mapping
- [x] Riepilogo della fase

## Fase 2 — Server MCP
### 2.1 Struttura
- [x] `Crm.McpServer` con SDK MCP, trasporto HTTP, registrazione dei service
- [x] Filtro dei tool per ruolo (intestazione HTTP simulata)
- [x] Errori strutturati dei tool (`IsError`, codice, messaggio)
- [x] Proiezioni di uscita compatte, senza campi di audit
### 2.2 Tool di lettura (8)
- [x] `search_customers`
- [x] `list_interventions`
- [x] `list_technicians`
- [x] `get_technician_availability`
- [x] `list_expiring_plant_checks`
- [x] `list_contracts`
- [x] `get_contract_details`
- [x] `list_practices`
### 2.3 Tool di scrittura (5)
- [x] `create_intervention`
- [x] `schedule_intervention`
- [x] `reschedule_intervention`
- [x] `create_practice`
- [x] `renew_contract`
### 2.4 Chiusura
- [x] Prova con un client semplice per ogni ruolo
- [x] Documentazione dei tool in `docs/`
- [x] Riepilogo della fase
### 2.5 Estensioni (solo se avanza tempo)
- [ ] `cancel_intervention`
- [ ] `add_intervention_note`
- [ ] `update_practice_status`
- [ ] `update_customer_contact`

## Fase 3 — Harness agentico
### 3.1 Astrazioni
- [x] `ILlmProvider` e tipi normalizzati (messaggi, tool, chiamate multiple, token, ragionamento)
- [x] `OllamaProvider`
- [x] `FakeLlmProvider` deterministico
### 3.2 Client MCP
- [x] Connessione HTTP con intestazione del ruolo
- [x] Elenco tool e chiamate, gestione di `McpProtocolException`, `IsError`, timeout
### 3.3 Ciclo agentico (`AgentLoop`)
- [x] Ciclo scritto a mano: modello → tool → risultato → modello
- [x] Numero massimo di iterazioni
- [x] Condizioni di arresto: risposta finale, limite, errore non recuperabile, conferma negata
- [x] Gestione tool non disponibile, fallito, parametri non validi
- [x] Conferma dell'utente prima di ogni scrittura (rifiuto come esito normale)
- [x] Strategia di taglio della cronologia
- [x] Prompt di sistema (italiano, richieste ambigue e fuori ambito)
### 3.4 Log e prova
- [x] `LogsDbContext` e tabella dei log in file SQLite separato
- [x] Log strutturato di ogni passo, con token e durata
- [x] Test del ciclo con `FakeLlmProvider` (limite, errori, conferma negata)
- [x] Prova da console con il modello reale
- [x] Riepilogo della fase

## Fase 4 — Interfaccia Blazor
- [x] `Web.App` con MudBlazor, scelta del ruolo
- [x] Pagina chat con ViewModel
- [x] Finestra di conferma per le scritture (`MudDialog`)
- [x] Pannello log (tool, parametri, risultati, token)
- [x] Vista calendario degli interventi (legge dai service)
- [x] Riepilogo della fase

## Fase 5 — Test e valutazione
- [x] `Agent.Evals`: esecutore degli scenari (esito, token, durata)
- [x] Almeno 12 scenari con richiesta, esito atteso, esito ottenuto
- [x] Scenari anomali: ambiguo, fuori ambito, errore di un tool, conferma negata, tool non esposto
- [x] Ripetizioni per misurare la variabilità (anche `think` attivo/disattivo)
- [x] Classificazione degli errori osservati
- [x] Token per scenario e stima del costo di esercizio
- [x] Screenshot e log degli scenari
- [ ] (Opzionale) confronto tra due modelli locali — non fatto, dichiarato come limite in `docs/phase5-summary.md`
- [x] Riepilogo della fase (`docs/phase5-summary.md`, chiusa il 1 novembre 2026)

## Fase 6 — Report
- [x] Obiettivi misurabili e tabella di tracciabilità requisiti (`docs/report/obiettivi-e-tracciabilita.md`)
- [x] Contesto teorico e applicativo (`docs/report/contestualizzazione.md`, riferimenti [BIB] da inserire con la bibliografia)
- [x] Diagramma dei casi d'uso (`docs/diagrams/use-cases.md`)
- [x] Diagramma delle classi (server MCP e harness) (`docs/diagrams/classes.md`)
- [x] Diagramma di sequenza di un ciclo agentico con chiamata a tool (`docs/diagrams/sequence.md`)
- [x] Schema ER (`docs/diagrams/er.md`)
- [x] Documentazione dei tool (sintesi in `docs/report/tool-sintesi.md`; completa in `docs/mcp-tools.md`)
- [x] Snippet commentati (ciclo agentico e almeno un tool) (`docs/report/snippet-commentati.md`)
- [x] Resoconto del processo e uso di assistenti AI (`docs/report/processo-e-uso-ai.md`)
- [x] Fasi di lavoro con Gantt (in `docs/report/processo-e-uso-ai.md`)
- [x] Valutazione dei risultati, analisi critica, benefici, sviluppi futuri (`docs/report/valutazione-e-sviluppi.md`; estratti di log da scegliere)
- [x] Bibliografia (`docs/report/bibliografia.md`: 10 fonti verificate il 2 nov 2026, 2 paper; un secondo articolo sulla sicurezza degli agenti è facoltativo)
- [x] Descrizione degli aspetti progettuali (`docs/report/aspetti-progettuali.md`, testo di collegamento tra diagrammi, tool e snippet)
- [ ] Compilazione nel template ufficiale ed esportazione in PDF
- [ ] Chiarimenti al docente (limite di lunghezza, allegati, zip del codice), da inviare

## Fase 7 — Buffer e consegna
- [ ] Revisione del codice e del report
- [x] `README.md` completo (installazione ed esecuzione da zero) — comandi da riprovare su una copia pulita
- [x] Controllo dei segreti nel repository e nella cronologia
- [x] Tag della versione consegnata (`v1.0.0` creato in locale il 19 nov 2026 su `f54c8ed`; non ancora inviato al remoto; da spostare se si committa altro prima della consegna)
- [ ] Repository pubblico
- [ ] Consegna in piattaforma (PDF, link, hash del commit)
