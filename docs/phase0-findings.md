# Fase 0 — Risultati delle verifiche (22 ottobre 2026)

## Ambiente
- .NET SDK 10.0.401, Ollama 0.32.1, GPU RTX 5070 (12 GB VRAM), 32 GB RAM.
- La soluzione è `FieldServiceAgent.slnx`: da .NET 10 `dotnet new sln` crea il formato `.slnx` (XML) al posto di `.sln`. Si mantiene `.slnx`.
- Scaffolding: 9 progetti in `src/` e 3 in `tests/`, con i relativi riferimenti. `dotnet build` senza errori né avvisi.

## `DisableTransitiveProjectReferences` — funziona
Impostato in `Crm.McpServer` e `Web.App`. Prova eseguita con un tipo `ProbeEntity` in `Crm.Entities`:
- senza il flag, `Crm.McpServer` compila codice che usa direttamente l'entità (perdita dell'incapsulamento);
- con il flag, errore `CS0234` (spazio dei nomi `Crm.Entities` non trovato);
- a runtime le DLL transitive (`Crm.Data`, `Crm.Mapping`, `Crm.Entities`) vengono comunque copiate nell'output dell'host, quindi i service funzionano.

Conclusione: il compilatore fa rispettare la regola, **non serve un test di architettura** (si può aggiungerne uno come rete di sicurezza in seguito). Gli host devono referenziare direttamente tutto ciò che usano (`Crm.Models`, `Crm.Shared`).

## SDK MCP per C# su .NET 10 — funziona
Pacchetti `ModelContextProtocol` e `ModelContextProtocol.AspNetCore` **2.3.0** (ultima stabile). Prova con server HTTP (`MapMcp("/mcp")`) e client (`HttpClientTransport` + `McpClient.CreateAsync`):

| Aspetto | Esito |
|---|---|
| Elenco tool e schema dei parametri | Generati dalla firma del metodo e da `[Description]`; i parametri obbligatori sono in `required` |
| Chiamata di un tool | OK; il risultato torna come `Content` testuale |
| Intestazione HTTP personalizzata (ruolo) | Arriva al tool tramite `IHttpContextAccessor` |
| **Filtro dei tool per ruolo** | OK con `WithHttpTransport(o => o.ConfigureSessionOptions = ...)`: si rimuovono i tool non permessi da `opts.ToolCollection` per sessione. Il ruolo `Administration` non vede `write_thing`; chiamarlo dà `McpProtocolException: Unknown tool` |
| Tool inesistente | Il client lancia `McpProtocolException`: l'harness deve intercettarla e trasformarla in un esito per il modello |
| Parametri non validi (tipo errato) | `IsError = true` ma con messaggio generico (`An error occurred invoking 'add_numbers'`): **il modello non può correggersi con questo testo** |

Implicazioni per il design:
1. I tool devono validare i parametri e restituire un errore strutturato (codice + messaggio) con `IsError = true`; non ci si può affidare agli errori di deserializzazione dell'SDK.
2. L'harness deve gestire sia `IsError`, sia `McpProtocolException`, sia i timeout di rete.
3. Il filtro per ruolo per sessione è sufficiente per la regola "il server espone solo i tool permessi"; va comunque coperto da test.

Il codice della prova non è nel repository (era un progetto usa e getta); i punti rilevanti sono sopra.

## Ollama — modelli
Installato: 0.32.1, servizio non attivo all'avvio (da avviare con `ollama serve`). Modello presente: `qwen2:7b` (vecchio, solo come riferimento).

Il catalogo con filtro "tools" non mostra varianti da 12-16B. Candidati che entrano o quasi in 12 GB (dati dalle pagine della libreria, da verificare dopo il download):

| Modello | Dimensione | Note |
|---|---|---|
| `ornith-1.5:9b` | 6,6 GB | Contesto 256K, tool calling, input immagini; sviluppatore e licenza non indicati nella pagina |
| `bonsai-2:27b` | 8,3 GB | Pesi ternari, Apache 2.0 (Prism ML), tool calling e thinking; 27B in meno di 12 GB |
| `qwen3.8:27b` | 18 GB | Non entra in VRAM: richiederebbe offload su CPU, lento |
| `ornith-1.5:35b` | 23 GB | MoE con circa 3B parametri attivi; offload su CPU/RAM |

Non adatti: `nimble-v3` (modello di classificazione, non chat, licenza non commerciale).

## Ollama — prova di tool calling su `ornith-1.5:9b` (23 ottobre 2026)
Prova preliminare: una sola esecuzione per caso, temperatura 0, API `/api/chat` di Ollama, 4 tool finti (3 letture, 1 scrittura), prompt di sistema in inglese con obbligo di rispondere in italiano. Script usa e getta, non nel repository.

**Prestazioni (RTX 5070, 12 GB)**
- Circa 78-81 token/s in generazione, 100% su GPU.
- Memoria del modello: 5,8 GB con contesto 8K, 6,1 GB con 16K, 6,6 GB con 32K. Resta ampio margine in 12 GB.
- Contesto: un prompt di 14.218 token è stato letto in 4,5 s (circa 3.000 token/s) e il modello ha contato correttamente 400 righe.
- Il primo caricamento del modello costa circa 30 s; poi le risposte sono in 1-4 s.

**Qualità (con pensiero attivo, impostazione predefinita)**

| Caso | Esito |
|---|---|
| Interventi urgenti non assegnati | Tool giusto con filtri corretti (`priority`, `unassigned_only`, intervallo di date della settimana) |
| Cerca il cliente Rossi | Tool giusto |
| Programma l'intervento 12 col tecnico 3 domani alle 9 | Tool di scrittura con parametri corretti (data ISO calcolata); non si accorge che "domani" è sabato |
| Richiesta fuori ambito (meteo) | Rifiuta in italiano senza chiamare tool, ma risposta prolissa con emoji |
| Richiesta ambigua ("sposta quello di ieri") | Non chiede chiarimenti: chiama `list_interventions` per ieri (esplorazione ragionevole, ma non è il comportamento atteso) |
| Risultato di un tool restituito al modello | Risposta finale in italiano, corretta, con tabella |
| Errore strutturato `SKILL_MISMATCH` | Capisce l'errore e richiama 3 volte `get_technician_availability` **nello stesso turno**: l'harness deve gestire più chiamate in un solo messaggio |

**Pensiero (thinking)**
- Attivo di default: ragiona in inglese e produce molti token in più (611 token in uscita per una sola chiamata di tool, contro 27-72 senza pensiero). Costa tempo e token, e va contato nei costi di esercizio.
- Con `think: false` (stessa prova): sul primo caso il modello sostiene di non avere un tool di lettura e non chiama nulla (errore grave); la richiesta ambigua invece viene gestita meglio (chiede quale intervento). Con una sola esecuzione per caso non si può dire quale impostazione sia migliore: da misurare con più ripetizioni nella fase 5.

**Implicazioni per l'harness**
- `ILlmProvider` deve normalizzare: contenuto, ragionamento (da non mostrare né rimandare come contenuto), chiamate multiple di tool, conteggio dei token.
- `think` va esposto come opzione del provider, non cablato.
- Prompt di sistema: aggiungere una regola esplicita sulle richieste ambigue (chiedere chiarimenti prima di chiamare tool) e sulla sobrietà delle risposte.
- Contesto utilizzabile: almeno 32K in GPU senza problemi; il taglio della cronologia (fase 3) serve soprattutto per costo e latenza, non per memoria.

**Decisione provvisoria:** `ornith-1.5:9b` è adeguato come modello di sviluppo. `bonsai-2:27b` si scarica solo se serve il confronto tra modelli della fase 5. Da verificare: licenza e sviluppatore di Ornith (la pagina Ollama non li riporta).
