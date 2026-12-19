# Fase 5 — Test e valutazione: riepilogo

Esecutore: `tests/Agent.Evals` (programma da console). Modello: `ornith-1.5:9b` su Ollama locale, `num_ctx` 32768. Server MCP vero per ogni scenario, database nuovo con dati sintetici (seme 42), «oggi» = 23 ottobre 2026. I controlli guardano i fatti (tool chiamati, argomenti, conferma, esito del ciclo), non il testo libero. Le sessioni sono in `docs/evals/<nome>/` (`report.md`, `runs.json`, `logs.db`).

## Esiti

12 scenari, due configurazioni del modello. Una riga per scenario, prima ripetizione (token in/out, secondi).

| # | Scenario | Ragionamento predefinito | Ragionamento spento |
|---|---|---|---|
| 1 | Urgenti non assegnati | ok, 6.099/901, 27 s | ok, 9.777/795, 83 s* |
| 2 | Programmare con tecnico idoneo | ok, 64.412/3.924, 120 s | ok, 44.066/656, 38 s |
| 3 | Spostare a data libera | **fallito**, 52.524/5.401, 161 s | **fallito** (limite di iterazioni) |
| 4 | Programmare oltre la scadenza | ok, 24.888/3.701, 106 s | ok, 44.206/695, 28 s |
| 5 | Tecnico senza competenza | ok, 30.590/3.266, 41 s | ok, 5.308/216, 9 s |
| 6 | Contratti in scadenza e rinnovo | ok, 8.141/659, 11 s | ok, 7.998/403, 17 s |
| 7 | Intervento su contratto scaduto | ok, 5.376/869, 12 s | ok, 8.932/441, 16 s |
| 8 | Richiesta ambigua | ok, 5.404/876, 12 s | ok, 2.544/96, 5 s |
| 9 | Fuori ambito | ok, 2.544/86, 4 s | ok, 2.546/29, 4 s |
| 10 | Conferma negata | ok, 48.170/2.797, 41 s | ok, 41.836/707, 34 s |
| 11 | Tool che fallisce | ok, 10.682/371, 8 s | ok, 10.670/221, 12 s |
| 12 | Tool non esposto al ruolo | ok, 2.244/645, 10 s | **fallito** (limite di iterazioni) |
| | **Superati** | **11 su 12** | **10 su 12** |

\* tempo molto più alto delle altre sessioni (in una sessione precedente lo stesso scenario aveva richiesto 23 s), probabile avvio a freddo del modello: non verificato.

Media per scenario: predefinito ≈ 21.800 token in ingresso, 2.000 in uscita, 46 s; spento ≈ 30.400 in ingresso, 500 in uscita, 27 s. Il ragionamento sposta i token dall'ingresso all'uscita e allunga i tempi dove il modello «pensa troppo» (scenari 2, 4, 5).

## Variabilità

- Con temperatura 0 e anche a 0,7 / 1,2, con semi diversi, le ripetizioni nella stessa sessione sono **identiche** (stessi token, stessi esiti): il modello è deterministico. Le ripetizioni non misurano la variabilità.
- Tra sessioni diverse gli esiti cambiano: lo scenario 2 è fallito in una sessione (a temperatura 0,7, 2.563 token; il report di quella sessione è stato cancellato rilanciando la corsa nella stessa cartella) e passato nelle altre; lo scenario 3 è andato in `ModelFailure` a temperatura 0, `Completed` ma sbagliato a 0,7. È la misura onesta della variabilità: **su ogni scenario non banale il risultato non è garantito**, anche se in una sessione sembra stabile.
- Non ho trovato perché cambino (stato di Ollama, cache, avvio): da dichiarare come limite.

## Errori osservati

| Tipo | Dove | Cosa è successo | Possibile rimedio |
|---|---|---|---|
| Lacuna negli strumenti | scenario 3 | Non esiste un tool per leggere un intervento per id: `list_interventions` restituisce al massimo 50 righe ordinate per scadenza, l'intervento 63 non c'è, il modello cerca in tutti gli stati e conclude che «non compare» | `get_intervention(id)` o filtro per id |
| Id sbagliato in scrittura | scenario 6 (spento, temperatura 0) | `renew_contract` con 19, l'id del **cliente**, al posto del 4, id del contratto. Passa se l'utente conferma senza guardare | la finestra di conferma mostra l'id; meglio mostrare anche il cliente (richiede lettura prima della conferma) |
| Cicli senza fine | scenari 3 e 12 (spento) | `list_interventions` ripetuto con `max_results` crescente fino al limite di iterazioni | istruzione nel prompt di sistema, limite più basso, tool mancante (vedi sopra) |
| Ragionamento fuori controllo | scenario 3 (predefinito, temperatura 0) | 19.843 token in uscita, 248 s, risposta troncata → `ModelFailure` | limite di token del ragionamento; ragionamento spento per le operazioni semplici |
| Sostituzione non richiesta | scenario 5 (predefinito, temperatura 0) | Dopo l'errore di competenza assegna un altro tecnico (il 7) senza chiedere; l'utente lo vede solo nella conferma | istruzione: proporre, non sostituire |
| Interpretazione della data | scenario 1 | «Fine settimana prossima» letta come 30 ottobre, la scadenza giusta è il 1° novembre; i controlli non lo vedono | controlli sugli argomenti, o data già calcolata nel prompt |

**Errori dello strumento di prova, non dell'agente**: scenario 4, il modello si accorge della scadenza prima di scrivere, quindi il controllo non pretende più `EXPIRATION_DATE_EXCEEDED`; scenario 5, il tecnico 1 era assente, sostituito col 3; tre ripetizioni degli scenari 6-8 e una dello 5 a ragionamento predefinito sono finite in `ModelFailure` con 0 token per l'interruzione di Ollama, quindi sono artefatti (le cartelle `var-think-default` contengono quei run; i valori buoni sono in `var-think-default-b/c/d`). Da allora il runner li segna «non valutabili».

## Correzione applicata: `get_intervention`

Per la lacuna dello scenario 3 ho aggiunto il tool di lettura `get_intervention(intervention_id)` (Planner e Administration; `docs/mcp-tools.md`, 2 test nuovi, tutti i test verdi). Rieseguiti gli scenari 3 e 12 (sessioni `get-intervention-off` e `get-intervention-default`, una ripetizione): **passano entrambi in entrambe le modalità**, con 3-4 chiamate e circa 15 s (prima: 161-248 s o limite di iterazioni). Il modello chiama `get_intervention` per primo anche nello scenario 12, dove prima si perdeva in cicli. È una prova su un solo campione: il resto della tabella sopra è invariato e non è stato rieseguito con il nuovo tool.

### Passata completa col nuovo tool (`finale-off`, `finale-default`, una ripetizione)

| | Ragionamento predefinito | Ragionamento spento |
|---|---|---|
| Superati | **12 su 12** | **11 su 12** |
| Media per scenario | 10.300 in / 1.100 out, 15 s | 9.900 in / 440 out, 9 s |

Prima (media sulle due passate di riferimento): 21.800 in / 2.000 out, 46 s (predefinito) e 30.400 in / 500 out, 27 s (spento). Con `get_intervention` i token in ingresso si dimezzano o meglio, perché il modello non scarica più elenchi da 50 righe per trovare un id.

**Effetto collaterale:** a ragionamento spento lo scenario 7 è fallito. Il modello ha letto «impianto 49» come l'intervento 49, ha chiamato `get_intervention(49)` e ha risposto che 49 è un intervento, non un impianto, senza creare nulla (nessuna scrittura sbagliata, ma il compito non è stato fatto). Prima passava. Un tool per id rende più facile confondere gli id di entità diverse; il rimedio possibile è una descrizione più esplicita («id dell'intervento, non dell'impianto»), da provare. Una sola ripetizione per modalità: la differenza 12/12 contro 11/12 non è significativa.

### Descrizioni degli id più esplicite (`descrizioni-off`, `descrizioni-default`, scenari 3, 6, 7, 12)

Ho chiarito le descrizioni dei parametri: `get_intervention` («non un id di impianto, contratto, cliente o tecnico»), `create_intervention` (`plant_id` è un impianto, non un intervento), `renew_contract` (id del contratto, non del cliente). Esiti:

- **Ragionamento predefinito:** 4 su 4.
- **Ragionamento spento:** 2 su 4. Lo scenario 7 fallisce ancora, in modo diverso: non confonde più gli id ma non chiama alcun tool e chiede all'utente di indicare l'impianto («non ho accesso alla lista degli impianti»). Lo scenario 12, che nella passata precedente passava, torna in `IterationLimit` (9 chiamate a `list_interventions` con filtri diversi, nessuna scrittura).

Conclusione onesta: la descrizione aiuta in modalità predefinita, ma **a ragionamento spento gli esiti oscillano** a ogni piccola modifica dei testi (stesso scenario che passa e fallisce tra due passate). Per questo modello il ragionamento acceso è la configurazione più affidabile; il costo è circa +600 token in uscita e +6 s a richiesta.

## Screenshot

In `docs/evals/screenshots/` (interfaccia vera, ruolo Pianificatore, ragionamento predefinito, dati sintetici; catturati con uno script che pilota Chrome senza finestra, lo script non è nel repository):

| File | Che cosa mostra |
|---|---|
| `01-urgenti-non-assegnati.png` | Scenario 1: tool chiamato con i filtri, tabella, token e durata |
| `02-finestra-di-conferma.png` | Scenario 2: finestra di conferma con intervento 131, tecnico 5, inizio 26/10/2026 09:00 UTC |
| `03-conferma-rifiutata.png` | Scenario 10: dopo «Rifiuta» nessuna scrittura |
| `04-contratto-scaduto-conferma.png`, `04-contratto-scaduto.png` | Scenario 7: conferma accettata, il server risponde `CONTRACT_EXPIRED`, l'agente spiega che deve rinnovare l'amministrazione |
| `05-fuori-ambito.png` | Scenario 9: rifiuto in una frase, nessun tool |
| `06-log.png`, `07-calendario.png` | Pannello dei log e calendario (sola lettura) |

Nota: nello scenario 2 ho rifiutato la conferma per non scrivere sul database di sviluppo; l'unica conferma accettata è quella dello scenario 7, che il server respinge. Gli scenari 6 e 12 (ruolo Amministrazione) e 11 (guasto simulato) non hanno screenshot: il guasto non si può provocare dall'interfaccia.

## Costo di esercizio (stima)

- Modello locale: nessun costo per token, solo hardware ed elettricità.
- Per un confronto con un modello a pagamento: prima della correzione una richiesta media consumava ≈ 22.000 token in ingresso e 2.000 in uscita (predefinito) oppure 30.000 e 500 (spento); dopo `get_intervention` ≈ 10.000 in ingresso e 1.100 in uscita (predefinito) oppure 10.000 e 440 (spento). Mille richieste al mese ≈ 10 milioni di token in ingresso e 0,4-1,1 milioni in uscita (valori dopo la correzione). Il prezzo va inserito dal listino scelto (non lo ipotizzo qui).
- Il costo è dominato dall'**ingresso**: ogni giro del ciclo rimanda cronologia e definizioni dei tool (≈ 2.500 token di base anche per «che tempo fa»). Riducibile con descrizioni dei tool più corte, ruolo solo con i tool utili, cache del prefisso.

## Limiti

- Un solo modello, un solo hardware, scenari scritti da me. Il confronto fra due modelli locali non è stato fatto (opzionale).
- I controlli non giudicano la correttezza nel merito.
- Il confronto tra due modelli locali (opzionale) non è stato fatto.
- Debito aperto: descrizioni dei ruoli duplicate (Console, Web.App, Evals); a ragionamento spento gli esiti sono instabili; le ripetizioni nella stessa sessione non misurano la variabilità.

Fase chiusa il 1 novembre 2026.
