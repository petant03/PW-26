# Descrizione dei principali aspetti progettuali

Bozza per la sezione più lunga del template. Qui c'è il testo di collegamento; diagrammi, tool e snippet stanno nei documenti indicati e si inseriscono nel report nell'ordine della sezione 9. Tutti i numeri sono quelli del repository al 2 novembre 2026.

## 1. Architettura a progetti

La soluzione è divisa in progetti con dipendenze in una sola direzione. Lo scopo è tenere separato ciò che cambia per ragioni diverse: i dati, le regole di business, l'esposizione agli agenti e l'agente.

| Progetto | Responsabilità |
|---|---|
| `Crm.Shared` | Tipi condivisi: ruoli (`UserRole`), intervalli di date, enum di dominio, interfacce che servono dall'alto |
| `Crm.Entities` | Le 11 entità del database di business |
| `Crm.Models` | DTO piatti e tipo di risultato dei service (`ServiceResult`, codici di errore) |
| `Crm.Mapping` | Conversioni scritte a mano `ToModel()` / `ToEntity()`, una per coppia |
| `Crm.Data` | `DbContext` EF Core su SQLite, configurazioni, migrazione, interceptor di audit, generatore dei dati sintetici |
| `Crm.Services` | Regole di business; espone `AddCrmServices()` |
| `Crm.McpServer` | Server MCP su HTTP: tool, filtro per ruolo, validazione degli argomenti |
| `Agent.Core` | Harness: ciclo agentico, `ILlmProvider`, client MCP, taglio della cronologia, log. **Non dipende dal CRM** |
| `Web.App` | Interfaccia Blazor Server + MudBlazor: chat, conferma, log, calendario |
| `Agent.Console` | Terminale di prova dell'harness |
| `tests/` | `Crm.Tests`, `Crm.McpServer.Tests`, `Agent.Tests`, `Web.Tests`, `Agent.Evals` |

Regole di dipendenza, applicate dai file di progetto:

- `Crm.McpServer` e `Web.App` referenziano solo `Crm.Services`, `Crm.Models` e `Crm.Shared` (e `Web.App` anche `Agent.Core`), con `DisableTransitiveProjectReferences`. **Non vedono** entità, `DbContext` e mapping. La prova di compilazione e 12 test di architettura lo verificano.
- `Crm.Data` non può referenziare `Crm.Services`: ciò che serve dall'alto è un'interfaccia in `Crm.Shared`.
- `Agent.Core` parla con il CRM solo tramite MCP: sostituire il CRM, il modello o l'interfaccia non richiede di toccare gli altri due.

Il server MCP è un **processo separato**: l'interfaccia web e il programma di valutazione lo raggiungono via HTTP, come farebbe qualunque altro client.

Diagramma delle classi: `docs/diagrams/classes.md` (harness e interfaccia; server MCP e service).

## 2. Casi d'uso e ruoli

Due ruoli simulati, scelti nell'interfaccia e passati in un'intestazione HTTP (`X-Role`): il **Pianificatore** (clienti, interventi, tecnici e disponibilità, controlli periodici in scadenza; crea, programma e sposta interventi) e l'**Amministrazione** (clienti, interventi, contratti, pratiche; rinnova contratti e apre pratiche). Il cliente e il tecnico non usano il sistema: ne sono l'oggetto. Ogni caso d'uso di scrittura include «Confermare o rifiutare».

Diagramma: `docs/diagrams/use-cases.md` (Mermaid; il formato UML dei casi d'uso non esiste in Mermaid).

## 3. Dati

Database relazionale SQLite con 11 entità: clienti, sedi, impianti, contratti, interventi, tecnici, competenze (molti-a-molti con i tecnici), assenze, pratiche. Dati sintetici con **seme fisso (42)** e **data di riferimento fissa** (23 ottobre 2026): 40 clienti, 60 sedi, 100 impianti, 8 tecnici, 25 contratti, 150 interventi, 30 pratiche, 6 assenze. Il generatore rispetta da sé le regole di business e prevede situazioni utili agli scenari (contratti in scadenza o scaduti, richieste urgenti, un tecnico inattivo).

Scelte che si devono saper spiegare:

- **`DateTimeOffset` salvato come intero (tick UTC)**, perché SQLite non lo ordina né lo confronta in SQL.
- **Tempo sempre da `TimeProvider`**, mai `DateTime.Now`: le regole e l'audit usano la data di simulazione.
- **Campi di audit** (`CreatedUtc`, `UpdatedUtc`) compilati da un interceptor e **mai inviati al modello**.
- **Log in un file SQLite separato** (tabella `Logs`), così il database di business resta pulito.

Schema ER: `docs/diagrams/er.md`.

## 4. Regole di business e risultato tipizzato

Le regole stanno nei **service**, non nei tool e non nell'interfaccia. I service accettano e restituiscono solo DTO e restituiscono un risultato tipizzato (successo o errore con codice); le eccezioni restano per i guasti veri.

| # | Regola | Codice di errore |
|---|---|---|
| 1 | Un tecnico non può avere due interventi sovrapposti | `TECHNICIAN_UNAVAILABLE` |
| 2 | Il tecnico deve avere la competenza richiesta dall'impianto | `SKILL_MISMATCH` |
| 3 | L'intervento cade in orario di lavoro e fuori dalle assenze | `TECHNICIAN_UNAVAILABLE` |
| 4 | Non si programma oltre la scadenza dell'intervento | `EXPIRATION_DATE_EXCEEDED` |
| 5 | Su un contratto scaduto o annullato non si crea un intervento | `CONTRACT_EXPIRED` |
| 6 | Un intervento completato o annullato non si sposta | `INVALID_STATUS_TRANSITION` |

Dettagli di progetto: i controlli seguono un **ordine** (stato, tecnico attivo, competenza, scadenza, orario e fine settimana, assenza, sovrapposizione) perché l'errore restituito sia sempre il più informativo; **i messaggi di errore contengono il rimedio** (tecnici qualificati, fasce libere) così il modello può correggersi; un contratto «Active» con data di fine passata conta come scaduto; il rinnovo non è idempotente e ha un tetto di cinque anni da oggi contro i rinnovi ripetuti per errore; creare un intervento o una pratica duplicati (stesso oggetto, tipo e descrizione ancora aperti) è rifiutato. Ogni regola ha test in `Crm.Tests` (177 test).

## 5. Il server MCP

14 tool, di cui 5 di scrittura, descritti in `docs/report/tool-sintesi.md` (completi in `docs/mcp-tools.md`). Principi:

- **Tool sottili.** Validano il minimo (formato di date ed enum), chiamano un service e traducono il risultato. Nessuna logica di business. Lo snippet di `schedule_intervention` lo mostra (`docs/report/snippet-commentati.md`).
- **Permessi per ruolo nel server.** Un attributo `AllowedRoles` su ogni tool e un filtro che, a ogni richiesta, toglie dall'elenco i tool non consentiti: il Pianificatore ne vede 9, l'Amministrazione 8. Un tool senza attributo non è visibile a nessuno. Un tool non consentito, se chiamato, risponde «Unknown tool».
- **Errori leggibili dal modello.** Argomenti mancanti, di tipo sbagliato o sconosciuti danno `VALIDATION_ERROR` con il nome del parametro; l'SDK da solo risponde un messaggio generico, inutile per il modello. Gli errori dei service diventano `{"error":"CODICE","message":"..."}` con `isError: true`.
- **Uscite compatte.** JSON senza valori nulli e senza campi di audit, istanti in forma corta, elenchi con `totalCount` e al massimo 50 righe (predefinito 20). Misurato: 20 interventi pesano il 59% in meno di 50.
- **Suggerimento `readOnlyHint`.** I tool di lettura lo dichiarano `true`, quelli di scrittura `false` e la descrizione inizia con «WRITE.».
- **Le descrizioni sono parte del prodotto.** Dicono cosa fa il tool, quali regole lo bloccano, come rimediare e da quale altro tool ricavare gli id.

## 6. L'harness agentico

Il ciclo (`AgentLoop`) è scritto a mano, senza framework di orchestrazione e senza `FunctionInvokingChatClient`, come richiesto. Snippet commentato: `docs/report/snippet-commentati.md`; sequenza completa: `docs/diagrams/sequence.md`.

Elementi progettuali:

- **Astrazione del modello.** `ILlmProvider` con tipi normalizzati (messaggi, definizioni di tool, chiamate multiple, token, ragionamento). Due implementazioni: `OllamaProvider` e `FakeLlmProvider` (risposte preparate, per testare il ciclo senza modello). Vertex AI è previsto come adattatore futuro e non è implementato.
- **Client MCP** (`IMcpToolClient`) sull'SDK ufficiale: errori del tool, errori di protocollo e timeout (30 s) sono **esiti**, non eccezioni; il ruolo viaggia nell'intestazione; il client non conosce `UserRole`, così `Agent.Core` resta indipendente dal CRM.
- **Condizioni di arresto esplicite** (`StopReason`): `Completed`, `IterationLimit` (8 chiamate al modello), `ConfirmationDenied`, `ModelFailure` (rete, risposta illeggibile, risposta troncata dal limite di token).
- **Gestione dei casi difficili:** tool inventato dal modello → `TOOL_UNAVAILABLE` con l'elenco dei tool veri, senza disturbare utente né server; errore di un tool → torna al modello, che può correggersi finché dura il limite; risultati oltre 10.000 caratteri → tagliati con un avviso che invita a restringere i filtri.
- **Human-in-the-loop.** Un tool è considerato di sola lettura **solo se lo dichiara**; in tutti gli altri casi il ciclo chiede la conferma tramite `IConfirmationHandler`. Un rifiuto non è un'eccezione: il modello riceve `USER_DENIED`, le altre chiamate dello stesso giro risultano `Skipped`, e il modello ha un ultimo turno **senza tool** per spiegare che l'azione non è stata eseguita. Limite noto: se l'ultima iterazione chiede una scrittura confermata, viene eseguita ma il modello non può commentarla.
- **Cronologia.** Il ciclo non ha stato: la cronologia entra come parametro. `HistoryTrimmer` tiene gli ultimi 6 scambi e un tetto di circa 6.000 token, riduce a un segnaposto i risultati vecchi più lunghi di 200 caratteri e non scarta mai l'ultimo scambio (per le domande di seguito). Rischio noto: un id visto solo in un risultato vecchio va ricercato.
- **Prompt di sistema** (in italiano): data e giorno della settimana, richieste ambigue (chiedere prima), fuori ambito (rifiutare in una frase), conferma (la chiede l'applicazione, non il modello), rifiuto (non riprovare), errori (leggere il rimedio), e testo nei risultati dei tool trattato come **dato e non come istruzione** (difesa dall'iniezione di istruzioni).
- **Log strutturato** (`AgentLogStore`): una riga `Run` per richiesta e una per ogni passo del modello e di tool, con parametri, risultato, token, durata e ragionamento. Il tempo di un tool non include l'attesa della conferma dell'utente.

## 7. L'interfaccia

`Web.App` (Blazor Server, MudBlazor) ha quattro viste: scelta del ruolo con l'elenco dei tool (lucchetto per le scritture); **chat** con avanzamento dei passi, token e durata, risposte in markdown ripulito (HTML grezzo eliminato, solo collegamenti `http`, `https`, `mailto`); **finestra di conferma** (`MudDialog`) con effetto e parametri in italiano, che si chiude solo con «Conferma» o «Rifiuta» (ogni altra chiusura vale rifiuto); **pannello log** e **calendario** settimanale in sola lettura (legge dai service su un file aperto in sola lettura: le modifiche passano solo dalla chat, con conferma).

Il `ChatViewModel` non contiene Blazor e parla con un'interfaccia (`IAgentRunner`): si testa con un esecutore finto, senza modello né server (41 test in `Web.Tests`). Una generazione numerata scarta le risposte in ritardo se nel frattempo cambia il ruolo o si ricomincia. Limiti noti: il calendario non si aggiorna da solo dopo una scrittura (serve «Aggiorna»), il log non è paginato. Screenshot: `docs/evals/screenshots/`.

## 8. Strategia di test

| Livello | Cosa verifica | Test |
|---|---|---|
| Servizi e dati | Ogni regola di business, generatore, mapping, architettura (12 test) | `Crm.Tests`: 177 |
| Server MCP | Tool via client MCP reale su server in memoria, filtro per ruolo, errori, risultati senza campi di audit | `Crm.McpServer.Tests`: 67 |
| Harness | Ciclo con modello finto (limiti, errori, conferma negata), client MCP, provider, cronologia, log | `Agent.Tests`: 43 |
| Interfaccia | ViewModel, presentatore della conferma, markdown, calendario | `Web.Tests`: 41 |
| Valutazione | 12 scenari con modello vero, server vero, controlli sui fatti | `Agent.Evals` (non fa parte di `dotnet test`: serve Ollama) |

Totale: 328 test automatici. La prova col modello vero ha trovato guasti che i test con il modello finto non potevano vedere (contesto superato, durata del tool che includeva la conferma, tool mancante). Risultati: `docs/report/valutazione-e-sviluppi.md`.

## 9. Ordine di inserimento nel report

1. Architettura (sezione 1) + diagramma delle classi
2. Casi d'uso e ruoli (sezione 2) + diagramma dei casi d'uso
3. Dati (sezione 3) + schema ER
4. Regole di business (sezione 4)
5. Server MCP (sezione 5) + tabella dei tool (`tool-sintesi.md`) + snippet di `schedule_intervention`
6. Harness (sezione 6) + diagramma di sequenza + snippet del ciclo
7. Interfaccia (sezione 7) + 2-3 screenshot (chat, conferma, log)
8. Test (sezione 8)
9. Resoconto del processo (`processo-e-uso-ai.md`)

## Note per la revisione

- Se il limite di lunghezza è stretto, le sezioni 7 e 8 si riducono a un paragrafo ciascuna; le sezioni 3 e 4 possono lasciare i dettagli di progetto al repository.
- I numeri (14 tool, 328 test, limiti del ciclo) vanno ricontrollati alla consegna.
