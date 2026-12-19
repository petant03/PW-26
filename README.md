# Assistente interventi — Project Work PW 26

Progetto universitario (L-31, Informatica per le Aziende Digitali): un **agente AI** per una ditta di manutenzione di impianti elettrici e idraulici, con un **server MCP** che espone il CRM come tool e un **harness agentico scritto a mano** (nessun framework di orchestrazione). L'interfaccia è una chat Blazor con conferma dell'utente prima di ogni scrittura.

> I dati sono **sintetici** (generati con seme fisso) e l'organizzazione è **fittizia**. Nel repository non ci sono dati reali né segreti.

## Che cosa fa

- Due ruoli simulati, scelti nell'interfaccia: **Pianificatore** (interventi, tecnici, controlli periodici) e **Amministrazione** (contratti, pratiche).
- 14 tool MCP (9 di lettura, 5 di scrittura); ogni ruolo vede solo i propri. Elenco in [`docs/mcp-tools.md`](docs/mcp-tools.md).
- Ogni scrittura (creare, programmare, spostare un intervento; rinnovare un contratto; aprire una pratica) passa da una **finestra di conferma**: senza conferma non parte.
- Log strutturato di ogni passo (richieste al modello, tool, parametri, risultati, token) in un file SQLite separato, consultabile nella pagina «Log».
- Calendario settimanale degli interventi, in sola lettura.

## Requisiti

| Requisito | Note |
|---|---|
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | Il progetto usa .NET 10 (LTS); provato con 10.0.401 |
| [Ollama](https://ollama.com/) | Modello locale; circa 6,6 GB di VRAM con il contesto usato (32.768 token) |
| Il modello `ornith-1.5:9b` | `ollama pull ornith-1.5:9b` (circa 6,6 GB) |

Sistema di sviluppo: Windows 11. Il codice è multipiattaforma, ma non è stato provato su altri sistemi.

## Installazione ed esecuzione (da zero)

Dalla radice del repository:

```bash
git clone <indirizzo del repository>
cd Project-Work
dotnet restore FieldServiceAgent.slnx
dotnet build FieldServiceAgent.slnx
ollama pull ornith-1.5:9b
```

Servono tre processi, in tre terminali:

```bash
ollama serve
```

```bash
dotnet run --project src/Crm.McpServer --no-launch-profile --urls http://localhost:5277 -- --environment Development
```

```bash
dotnet run --project src/Web.App --no-launch-profile --urls http://localhost:5027 -- --environment Development --Agent:McpEndpoint=http://localhost:5277/mcp
```

Poi aprire <http://localhost:5027>, scegliere il ruolo e scrivere una richiesta, per esempio:

- Pianificatore: «Quali interventi urgenti non assegnati scadono entro la fine della settimana prossima?»
- Pianificatore: «Programma l'intervento 131 con il tecnico 5 lunedì 26 ottobre alle 9» (compare la finestra di conferma)
- Amministrazione: «Quali contratti scadono nei prossimi 30 giorni?»

Il server MCP **crea e popola il database al primo avvio** (`src/Crm.McpServer/crm.db`, ignorato da Git). La «data di oggi» è fissa al 23 ottobre 2026 (impostazione `Crm:SimulatedNow`), così gli esempi funzionano sempre; il calendario legge lo stesso file in sola lettura.

> Se `Agent:SimulatedNow` (interfaccia) e `Crm:SimulatedNow` (server) non coincidono, il modello calcola le date su un giorno diverso. I valori predefiniti coincidono.

### Impostazioni

Sezione `Agent` di `src/Web.App/appsettings.json` (o argomenti `--Agent:...`):

| Chiave | Predefinito |
|---|---|
| `McpEndpoint` | `http://localhost:5277/mcp` |
| `OllamaBaseUrl` | `http://localhost:11434` |
| `Model` | `ornith-1.5:9b` |
| `Think` | non impostato (ragionamento predefinito del modello); `false` lo spegne |
| `LogsConnectionString` | `Data Source=agent-logs.db` |

Nessun segreto è necessario: il modello è locale e il ruolo viaggia in un'intestazione HTTP simulata (`X-Role`), senza autenticazione vera.

## Test

```bash
dotnet test FieldServiceAgent.slnx
```

328 test automatici (servizi e regole, server MCP con client reale, harness con modello finto, interfaccia). Non richiedono Ollama.

### Valutazione con il modello vero

12 scenari, un server MCP per scenario con database nuovo; richiede Ollama acceso:

```bash
dotnet run --project tests/Agent.Evals -- --repeat 1 --think default
```

Opzioni: `--only 1,2`, `--repeat N`, `--think on|off|default`, `--temperature`, `--model`, `--ollama`, `--out`. Il report (`report.md`, `runs.json`) si scrive in `docs/evals/<sessione>/`. Risultati e analisi: [`docs/phase5-summary.md`](docs/phase5-summary.md).

#### Come leggere il report

`report.md` si apre con un'anteprima Markdown; `runs.json` contiene gli stessi dati per elaborazioni. In testa c'è una tabella con una riga per scenario e ripetizione:

| Colonna | Significato |
|---|---|
| Scenario, Rip. | numero e titolo dello scenario, numero della ripetizione |
| Esito | `ok` se tutti i controlli passano, **`fallito`** se ne fallisce uno, `non valutabile` se il modello o il server non hanno risposto |
| Controlli | controlli superati sul totale |
| Tool | numero di chiamate di tool |
| Token in/out | token inviati al modello e generati, sommati su tutte le richieste dello scenario |
| Durata | tempo totale dello scenario |

Sotto la tabella, per ogni scenario:

- **Ruolo e conferma**: `Approve` o `Deny` è la risposta data automaticamente alle richieste di conferma.
- **Richiesta, esito atteso, esito ottenuto**: l'esito ottenuto inizia con il motivo di arresto (`Completed`, `IterationLimit`, `ConfirmationDenied`, `ModelFailure`) e riporta la risposta troncata a 300 caratteri.
- **`[x]` / `[ ]`**: controllo superato o no.
- **Righe `tool`**: le chiamate in ordine, con parametri e risultato; «(con conferma)» indica una scrittura.

Un `ToolError` non è per forza un problema: in alcuni scenari è il comportamento atteso (per esempio il rifiuto di una programmazione oltre la scadenza). Al contrario, `ok` significa solo che i controlli automatici sono passati: non giudica la qualità del testo della risposta, che va letta.

## Struttura

```
src/
  Crm.Shared       tipi condivisi (ruoli, intervalli, enum)
  Crm.Entities     entità del database
  Crm.Models       DTO e risultato dei service
  Crm.Mapping      conversioni scritte a mano
  Crm.Data         EF Core + SQLite, dati sintetici
  Crm.Services     regole di business
  Crm.McpServer    server MCP (tool, permessi per ruolo)
  Agent.Core       harness: ciclo agentico, modello, client MCP, log (non dipende dal CRM)
  Agent.Console    terminale di prova dell'harness
  Web.App          interfaccia Blazor Server + MudBlazor
tests/
  Crm.Tests, Crm.McpServer.Tests, Agent.Tests, Web.Tests   test automatici
  Agent.Evals      valutazione con modello vero
docs/              documentazione, diagrammi, valutazioni, bozze del report
```

Dipendenze, regole e motivazioni: [`docs/report/aspetti-progettuali.md`](docs/report/aspetti-progettuali.md).

## Documentazione

| Documento | Contenuto |
|---|---|
| [`docs/mcp-tools.md`](docs/mcp-tools.md) | Riferimento completo dei tool |
| [`docs/diagrams/`](docs/diagrams/README.md) | ER, casi d'uso, classi, sequenza (Mermaid + PNG) |
| [`docs/phase5-summary.md`](docs/phase5-summary.md) | Valutazione: esiti, errori, token, costi |
| [`docs/evals/`](docs/evals/) | Sessioni di valutazione e screenshot |
| [`docs/report/`](docs/report/) | Bozze delle sezioni del report, con il resoconto dell'uso di assistenti AI |
| [`ROADMAP.md`](ROADMAP.md) | Avanzamento |

## Vincoli di progetto

- Il ciclo agentico è scritto a mano: nessun Semantic Kernel, LangChain e simili; solo l'SDK ufficiale MCP e client dei fornitori di modelli.
- Nessun dato reale e nessun segreto nel codice o nella cronologia.
- Ogni tool di scrittura richiede la conferma dell'utente.
- Il tempo viene sempre da `TimeProvider`.
- Vertex AI è previsto come sviluppo futuro dietro `ILlmProvider`, non è implementato.

## Limiti noti

Un solo modello locale; scenari scritti dallo sviluppatore; una ripetizione per scenario e a ragionamento spento gli esiti oscillano; nessuna autenticazione vera; il calendario non si aggiorna da solo dopo una scrittura (serve «Aggiorna»). Dettagli in [`docs/phase5-summary.md`](docs/phase5-summary.md).

## Licenza

Non ancora indicata. Il modello `ornith-1.5:9b` è scaricato da Ollama: la sua licenza non è stata verificata.
