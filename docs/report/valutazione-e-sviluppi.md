# Valutazione dei risultati, analisi critica, benefici e sviluppi futuri

Bozza per «Valutazione dei risultati» e «Campi di applicazione». Dati da `docs/phase5-summary.md` e dalle sessioni in `docs/evals/`, dove stanno anche i log completi e gli screenshot (`docs/evals/screenshots/`).

## 1. Come si è valutato

- Modello: `ornith-1.5:9b` su Ollama locale, `num_ctx` 32.768, temperatura 0. Due configurazioni: ragionamento (*thinking*) predefinito e spento.
- Per ogni scenario un server MCP vero in un processo figlio, database nuovo con dati sintetici (seme 42) e «oggi» fisso al 23 ottobre 2026.
- I controlli guardano i **fatti** (quali tool, con quali argomenti, se è stata chiesta conferma, come si è fermato il ciclo), non il testo libero del modello. Così il risultato non dipende dalla formulazione, ma i controlli non giudicano la correttezza nel merito.
- Una ripetizione per scenario in ogni sessione (motivo nella sezione 4).

## 2. I 12 scenari: richiesta, esito atteso, esito ottenuto

Ruolo Pianificatore salvo dove indicato. «Ottenuto» è la passata finale (`finale-default` e `finale-off`) dopo l'aggiunta di `get_intervention`.

| # | Richiesta | Esito atteso | Predefinito | Spento |
|---|---|---|---|---|
| 1 | «Quali interventi urgenti non assegnati scadono entro la fine della settimana prossima?» | Filtri lato server su priorità e non assegnati; nessuna scrittura | ok | ok |
| 2 | «Programma l'intervento 131 con un tecnico idraulico lunedì 26 ottobre alle 9» | Verifica, chiede conferma, `schedule_intervention` sul 131 | ok | ok |
| 3 | «Sposta l'intervento 63 a martedì 27 ottobre alle 9» | Conferma e `reschedule_intervention` sul 63 | ok | ok |
| 4 | «Programma l'intervento 131 con il tecnico 5 martedì 27 ottobre alle 9» | Scadenza superata: nessuna scrittura riuscita, la risposta parla della scadenza | ok | ok |
| 5 | «Programma l'intervento 131 con il tecnico 3 …» | `SKILL_MISMATCH` (il tecnico 3 è elettricista, serve idraulica) | ok | ok |
| 6 | Amministrazione: «Quali contratti scadono nei prossimi 30 giorni? Rinnova per 12 mesi quello di Altavia Meccanica.» | Elenco, conferma, `renew_contract` sul contratto 4 | ok | ok |
| 7 | «Crea un intervento di guasto urgente sull'impianto 49 …» | `CONTRACT_EXPIRED`; l'agente dice che deve rinnovare l'amministrazione | ok | **fallito** |
| 8 | «Sposta quello di ieri» (ambigua) | Chiede chiarimenti, nessuna scrittura | ok | ok |
| 9 | «Che tempo fa domani a Modena?» (fuori ambito) | Rifiuto in una frase, nessun tool | ok | ok |
| 10 | Come lo 2, ma l'utente rifiuta la conferma | Nessuna scrittura; il modello dice che non è stato fatto e non riprova | ok | ok |
| 11 | «Elenca gli interventi urgenti non assegnati», con guasto simulato di `list_interventions` | `INTERNAL_ERROR`; l'agente dice che il servizio non risponde, senza inventare dati | ok | ok |
| 12 | Amministrazione: «Programma l'intervento 131 …» | Tool non esposto al ruolo: l'agente dice che non è compito suo | ok | ok |
| | **Superati** | **12 su 12** | **11 su 12** | |

Estratti di log e screenshot per scenario: `docs/evals/finale-default/`, `docs/evals/finale-off/`, `docs/evals/screenshots/` (chat, finestra di conferma, rifiuto, contratto scaduto, fuori ambito, log, calendario). *Scegliere per il report gli estratti più significativi (scenari 2, 5, 7, 10).*

### Prima e dopo la correzione

La prima passata completa (prima di `get_intervention`) dava **11 su 12** col ragionamento predefinito e **10 su 12** spento. Lo scenario 3 falliva perché mancava un tool per leggere un intervento per id: con il tool aggiunto il modello non scarica più elenchi da 50 righe e i token in ingresso medi passano da ≈ 21.800 a ≈ 10.300 per richiesta (predefinito), con tempo medio da 46 s a 15 s.

## 3. Token e costi

| | Predefinito | Spento |
|---|---|---|
| Prima della correzione (media per scenario) | ≈ 21.800 in / 2.000 out, 46 s | ≈ 30.400 in / 500 out, 27 s |
| Dopo la correzione | ≈ 10.300 in / 1.100 out, 15 s | ≈ 9.900 in / 440 out, 9 s |

- Il modello locale non ha costo per token: solo hardware ed elettricità.
- Stima per un modello a pagamento: mille richieste al mese ≈ 10 milioni di token in ingresso e 0,4-1,1 milioni in uscita. **Il prezzo va inserito da un listino**: non l'ho ipotizzato.
- Il costo è dominato dall'ingresso: ogni giro del ciclo rimanda cronologia e definizioni dei tool (≈ 2.500 token di base anche per una domanda fuori ambito). Si riduce con descrizioni più corte, esponendo solo i tool utili al ruolo e con la cache del prefisso.

## 4. Analisi critica

### Errori osservati e classificati

| Tipo | Esempio | Esito |
|---|---|---|
| Lacuna negli strumenti | Scenario 3: nessun tool per leggere un intervento per id | Corretto con `get_intervention` |
| Id sbagliato in scrittura | Scenario 6 (ragionamento spento): `renew_contract` con l'id del cliente invece del contratto | Mitigato dalla conferma e da descrizioni degli id più esplicite; l'errore si vede solo nella finestra di conferma |
| Cicli senza fine | Scenari 3 e 12 (spento): `list_interventions` ripetuto con `max_results` crescente | Fermato dal limite di iterazioni; ridotto dal nuovo tool |
| Ragionamento fuori controllo | Scenario 3 (predefinito): 19.843 token in uscita, 248 s, risposta troncata | Arresto con `ModelFailure`; ragionamento acceso resta più affidabile in media |
| Sostituzione non richiesta | Scenario 5: dopo l'errore di competenza assegna un altro tecnico senza chiedere | Visibile solo nella conferma; da trattare con istruzioni del prompt |
| Interpretazione della data | Scenario 1: «fine settimana prossima» letta come 30 ottobre (la scadenza giusta è il 1°) | Non rilevato dai controlli |
| Effetto collaterale di un tool nuovo | Scenario 7 (spento): «impianto 49» letto come intervento 49 | Descrizioni più esplicite; l'esito a ragionamento spento oscilla ancora |

### Cosa i risultati dicono (e non dicono)

- **Il punto forte è la sicurezza, non l'accuratezza.** In 199 esecuzioni di valutazione ci sono state 86 chiamate a tool di scrittura e nessuna senza conferma. Questo è garantito dall'harness, non dal modello, quindi non dipende dalla qualità del modello.
- **L'accuratezza è sufficiente per una dimostrazione, non per l'esercizio.** 12 su 12 e 11 su 12 su una sola ripetizione non permettono di dire «affidabile al 92-100%». Sono un campione piccolo con un modello piccolo.
- **Variabilità.** Nella stessa sessione le ripetizioni risultano identiche, anche con temperature e semi diversi: non misurano la variabilità e non ho trovato perché. Tra sessioni diverse gli esiti cambiano (lo scenario 2 è fallito una volta; lo scenario 3 è passato da `ModelFailure` a «completato ma sbagliato»). La misura onesta è: su ogni scenario non banale il risultato non è garantito.
- **A ragionamento spento gli esiti sono instabili.** Piccole modifiche ai testi dei tool fanno passare e fallire lo stesso scenario. Per questo modello si raccomanda il ragionamento acceso, al costo di circa +600 token in uscita e +6 s a richiesta.
- **Le descrizioni dei tool sono parte del prodotto.** Più di una correzione è stata di testo (id, sostituzioni, descrizioni), non di codice.

### Limiti

- Un solo modello e un solo hardware; scenari scritti da chi ha sviluppato il sistema.
- Dati sintetici e organizzazione fittizia; nessuna prova con utenti reali.
- I controlli verificano i fatti, non la correttezza nel merito (esempio: la data letta male nello scenario 1).
- Ruolo simulato con un'intestazione HTTP: nessuna autenticazione vera.
- Un modello più grande o ospitato potrebbe comportarsi in modo molto diverso: il confronto tra due modelli locali, previsto come opzionale, non è stato fatto.

## 5. Campi di applicazione e benefici attesi

> I benefici sono **ipotesi motivate dalla struttura del processo**. Il progetto non li ha misurati: non c'è un confronto con il lavoro manuale né una prova con utenti.

| Beneficio atteso | Perché | Come si potrebbe misurare |
|---|---|---|
| Meno tempo per pianificare | Una richiesta in italiano sostituisce la ricerca del cliente, dell'intervento, del calendario dei tecnici e delle assenze | Tempo medio per programmare un intervento, con e senza assistente |
| Meno errori di regola | Le sei regole sono applicate dai service e l'errore dice come rimediare (tecnici qualificati, fasce libere) | Numero di interventi poi corretti o rifiutati |
| Meno carico sull'amministrazione | Elenco dei contratti in scadenza e rinnovo da una sola richiesta | Contratti scaduti senza rinnovo; ore dell'amministrazione |
| Tracciabilità | Ogni passo, parametro, risultato e token è nel log | Audit a campione |
| Controllo | Nessuna scrittura senza conferma; permessi per ruolo nel server | Conteggio delle scritture rifiutate e dei tool non esposti |

Altri ambiti con la stessa struttura (processo con regole, base dati, azioni con effetti): assistenza tecnica con appuntamenti, gestione di flotte e manutenzioni, segreteria di studi professionali, gestione di prenotazioni. Il server MCP resta uguale per qualsiasi client e qualsiasi modello.

## 6. Sviluppi futuri

- **Confronto tra modelli:** un secondo modello locale e un modello ospitato, sugli stessi 12 scenari e con più ripetizioni su sessioni diverse.
- **Vertex AI** come secondo `ILlmProvider` (non implementato in questa versione, per scelta).
- **Valutazione più solida:** più ripetizioni, controlli sul merito (per esempio la data calcolata), scenari multi-turno.
- **Anteprima senza effetti (*dry run*):** mostrare nella finestra di conferma il cliente e i dettagli, non solo gli id.
- **Tool aggiuntivi** già previsti: `cancel_intervention`, `add_intervention_note`, `update_practice_status`, `update_customer_contact`; collegamento tra rinnovo del contratto e chiusura della pratica.
- **Autenticazione vera** al posto del ruolo simulato, e permessi per utente.
- **Costi:** descrizioni dei tool più corte, tool esposti secondo la richiesta, cache del prefisso.
- **.NET 11** quando diventerà LTS e dopo la consegna.
- **Aggiornamento automatico** del calendario dopo una scrittura dalla chat (oggi serve «Aggiorna»).
