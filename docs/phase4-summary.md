# Fase 4 — Interfaccia Blazor: riepilogo (chiusa il 31 ottobre 2026)

Completata il 31 ottobre. Le ore effettive vanno aggiunte a mano per il report.

## Risultato
`Web.App` è un'interfaccia Blazor Server interattiva con MudBlazor, in italiano, con tre pagine e la scelta del ruolo (Pianificatore o Amministrazione) nella barra. Test: 41 in `Web.Tests`.

| Pagina | Dove | Che cosa fa |
|---|---|---|
| Chat (`/`) | `Pages/Chat.razor`, `ChatViewModel` | Conversazione con l'agente: risposte in markdown, una riga per tool con esito e durata, token, avanzamento, interruzione, nuova conversazione, esempi per ruolo, elenco degli strumenti del ruolo. |
| Conferma | `Dialogs/ConfirmationDialog.razor`, `ConfirmationPresenter` | Finestra per ogni scrittura: titolo, effetto previsto e parametri in italiano. Solo Conferma o Rifiuta; ogni altra chiusura vale rifiuto. |
| Calendario (`/calendario`) | `Pages/CalendarPage.razor`, `CalendarViewModel`, `CalendarWeek` | Settimana per tecnico e giorno, interventi da assegnare. Sola lettura. |
| Log (`/log`) | `Pages/Logs.razor`, `LogRun` | Richieste dell'agente con passi del modello e dei tool: parametri, risultati, token, durata, ragionamento. |

## Scelte
- **Il ViewModel non conosce Blazor né il modello.** `ChatViewModel` parla con `IAgentRunner`; i test lo usano con un esecutore finto. Se cambia ruolo o si ricomincia mentre una richiesta è in corso, la risposta in ritardo viene scartata.
- **Il testo del modello non è fidato.** Il markdown è convertito senza HTML grezzo e con soli link http, https e mailto.
- **Il calendario non scrive.** Legge dai service, sullo stesso file SQLite del server MCP aperto con `Mode=ReadOnly`; il server resta l'unico a creare e modificare i dati. `Web.App` non vede `Crm.Entities`, `Crm.Data`, `Crm.Mapping` (`AddCrmServices` li nasconde).
- **«Oggi» è la data simulata** (`Agent:SimulatedNow`, da tenere uguale a `Crm:SimulatedNow` del server).
- **Le etichette italiane della conferma stanno nel presentatore**, non nel server: i tool restano in inglese.

## Debito aperto
- Il percorso del database del CRM è relativo (`../Crm.McpServer/crm.db`): vale da `src/Web.App`.
- Il calendario non si aggiorna da solo dopo una scrittura dalla chat: serve «Aggiorna».
- Il log è scritto a fine richiesta (un'eccezione perde le righe) e non ha paginazione.
- Nessuna riconnessione MCP dopo un guasto; la modale di riconnessione di Blazor è ancora in inglese.
- Etichette dei tool di scrittura duplicate nel presentatore.
- Conferma accettata non riprovata dal vivo nell'interfaccia (solo rifiuto); vale come prova da fare nella fase 5.
