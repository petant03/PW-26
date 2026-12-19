# Fase 1 — Back-end: riepilogo (chiusa il 26 ottobre 2026)

Completata il 26 ottobre. Le ore effettive vanno aggiunte a mano per il report.

## Risultato
Un back-end completo sul mini-CRM sintetico: entità, database SQLite con migrazione, dati sintetici riproducibili, sei service con tutte le regole di business e una suite di test. Gli host (server MCP e Blazor) lo useranno solo attraverso `AddCrmServices()` e le interfacce dei service.

| Progetto | Contenuto | Righe di codice |
|---|---|---|
| `Crm.Shared` | `UserRole`, `DateRange`, enum di dominio, `SkillNames` | 114 |
| `Crm.Entities` | `BaseIdEntity`, 11 entità | 152 |
| `Crm.Models` | modelli, filtri, richieste, `ServiceResult`, `ErrorCode` | 373 |
| `Crm.Mapping` | `ToModel()` / `ToEntity()` e proiezioni compatte | 431 |
| `Crm.Data` | `CrmDbContext`, 11 configurazioni, interceptor di audit, generatore di dati, migrazione `InitialCreate` | 736 |
| `Crm.Services` | 5 service di dominio, `FreeSlotCalculator`, inizializzatore del database | 712 |
| Test (`Crm.Tests`) | 170 casi di test, tutti superati | 1.904 |

## Service e regole di business

| Service | Operazioni |
|---|---|
| `CustomerService` | ricerca per nome, dettaglio |
| `TechnicianService` | elenco con competenze, fasce libere di un giorno |
| `InterventionService` | elenco con filtri, dettaglio, creazione, programmazione, spostamento |
| `ContractService` | elenco con scadenze, dettaglio, rinnovo |
| `PracticeService` | elenco, dettaglio, creazione, cambio di stato |
| `CrmDatabaseInitializer` | migrazioni e popolamento con dati sintetici (per gli host) |

| Regola | Dove | Codice di errore |
|---|---|---|
| 1. Nessuna sovrapposizione del tecnico | `InterventionService.CheckAssignmentAsync` | `TECHNICIAN_UNAVAILABLE` |
| 2. Competenza richiesta | `InterventionService.CheckAssignmentAsync` | `SKILL_MISMATCH` |
| 3. Orario di lavoro e assenze | `InterventionService.CheckAssignmentAsync` | `TECHNICIAN_UNAVAILABLE` |
| 4. Non oltre `ExpirationDate` | `InterventionService.CheckAssignmentAsync` | `EXPIRATION_DATE_EXCEEDED` |
| 5. Contratto scaduto | `InterventionService.CreateAsync` + `ContractRules` | `CONTRACT_EXPIRED` |
| 6. Completato o annullato non spostabile | `InterventionService.RescheduleAsync` | `INVALID_STATUS_TRANSITION` |

Ogni regola ha test dedicati (casi limite compresi: fine esatta sulla scadenza, intervalli adiacenti, interventi annullati ignorati, spostamento sul proprio slot).

## Verifiche di chiusura
- **Isolamento degli host.** Ho provato a usare `Crm.Entities`, `Crm.Data` e `Crm.Mapping` dal codice di `Crm.McpServer` e di `Web.App`: tutti e sei i tentativi sono respinti dal compilatore (`CS0234`). I file di prova sono stati rimossi.
- **Test di architettura** (`ArchitectureTests`, 12 casi) leggono i file di progetto: il flag `DisableTransitiveProjectReferences` negli host, nessun riferimento a Entities/Data/Mapping, `Agent.Core` senza dipendenze dal CRM, `Crm.Data` senza riferimento a `Crm.Services`, `Crm.Shared` senza dipendenze, nessun framework di cicli agentici tra i pacchetti.
- **Prova end-to-end** (`ServicesSmokeTests`): su un vero file SQLite, usando solo `AddCrmServices()` e le interfacce, si migra, si popola, si risponde alle domande degli scenari, si programma una richiesta urgente e la disponibilità del tecnico cambia di conseguenza, e la regola 5 blocca la creazione finché Administration non rinnova.

## Scoperte e decisioni
1. **Inizializzatore del database.** Gli host non vedono `Crm.Data`, quindi non possono creare il database né popolarlo. Ho aggiunto `ICrmDatabaseInitializer` in `Crm.Services` (non previsto all'inizio).
2. **Enum di dominio in `Crm.Shared`** e non in `Crm.Entities`, perché servono anche a `Crm.Models`, che non può referenziare le entità.
3. **Date.** `DateOnly`/`TimeOnly` per date e orari di calendario; `DateTimeOffset` per gli istanti, salvato come tick UTC perché SQLite non lo confronta né lo ordina in SQL. Tutto il sistema lavora in UTC; l'offset originale non si conserva.
4. **Soluzione in formato `.slnx`** (predefinito di .NET 10) invece di `.sln`.
5. **Modelli di proiezione compatti** (elenchi, disponibilità, contratti, pratiche, interventi) senza campi di audit e senza `BaseIdModel`: sono la forma che i tool MCP restituiranno al modello linguistico.
6. **Messaggi di errore con il rimedio** (tecnici qualificati, fasce libere del giorno, "Administration must renew…", competenze valide): il modello può correggersi senza un giro in più.
7. **Contratto con stato effettivo**: un contratto marcato `Active` con data di fine passata conta come scaduto, nei filtri e nella regola 5.
8. **Protezioni contro richieste ripetute**: duplicati di pratiche rifiutati, tetto di 5 anni ai rinnovi di contratto. La conferma dell'utente resta il controllo principale; queste sono difese in profondità.
9. **`InterventionNote.CreatedAt`** non esiste: la data della nota è `CreatedUtc`.

## Debito e punti aperti
- Nei suggerimenti di spostamento di un intervento, la sua vecchia fascia risulta ancora occupata.
- Rinnovare un contratto non chiude la pratica di rinnovo collegata.
- Non ancora implementati i service delle estensioni: annullamento di un intervento, note sugli interventi, aggiornamento dei contatti di un cliente.
- Gli elenchi sono limitati a 100 elementi (con il totale), per contenere i token.
- Nome della tabella dei log e struttura della voce di log: da decidere in fase 3.
- Licenza e sviluppatore di `ornith-1.5:9b` da verificare.

## Prossimo passo: fase 2 (server MCP)
`Crm.McpServer` con SDK 2.3.0 e trasporto HTTP, filtro dei tool per ruolo (`ConfigureSessionOptions`), errori strutturati con `IsError`, tool di lettura e scrittura come strati sottili sui service appena scritti. Il server userà `ICrmDatabaseInitializer` all'avvio, con un `TimeProvider` a data fissa.
