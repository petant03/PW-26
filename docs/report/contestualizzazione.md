# Contestualizzazione

Bozza per la «Parte seconda — Contestualizzazione» del report. Prima il contesto teorico, poi quello applicativo. I riferimenti tra parentesi quadre rimandano a `bibliografia.md`.

## 1. Contesto teorico

### 1.1 Modelli linguistici e uso di strumenti

Un modello linguistico di grandi dimensioni (LLM) produce testo a partire da un testo di ingresso. Da solo non legge un database né modifica dati: conosce solo ciò che è nel prompt e nei suoi parametri. Il *tool calling* (o *function calling*) colma questo limite: al modello si descrive un insieme di funzioni (nome, descrizione, schema dei parametri) e, invece di rispondere in prosa, può restituire una richiesta strutturata del tipo «chiama la funzione X con questi argomenti». Il modello non esegue nulla: è il programma che lo ospita a eseguire la funzione e a rimandargli il risultato. [2][5]

### 1.2 Agenti e ciclo agentico

Un agente è un LLM inserito in un ciclo: riceve una richiesta, decide se servono strumenti, li fa eseguire, legge i risultati e decide il passo successivo, finché ha una risposta finale. Il ciclo, in forma minima:

1. si invia al modello la conversazione e l'elenco dei tool;
2. se il modello risponde con testo, il ciclo termina;
3. se chiede uno o più tool, si eseguono, si aggiungono i risultati alla conversazione e si torna al punto 1.

Un ciclo così semplice, lasciato libero, ha rischi noti: non termina, ripete la stessa chiamata, agisce sui dati in modo irreversibile, consuma molti token. Per questo intorno al modello serve un *harness* (letteralmente «imbracatura»): il codice che fissa il numero massimo di giri, le condizioni di arresto, la gestione degli errori dei tool, la conferma dell'utente prima delle azioni con effetti, la registrazione di ogni passo. Nel progetto l'harness è scritto a mano, senza framework di orchestrazione, perché è l'oggetto di studio richiesto dalla traccia. [1][10]

### 1.3 Model Context Protocol (MCP)

MCP è un protocollo aperto che separa chi *offre* strumenti (server) da chi li *usa* (client dell'applicazione con il modello). Il server pubblica i propri tool con nome, descrizione e schema dei parametri; il client li elenca e li invoca con un formato comune, qui sul trasporto HTTP. Ne derivano tre vantaggi che il progetto sfrutta:

- il server è un processo separato e può servire più client e più modelli senza modifiche;
- l'elenco dei tool è dinamico: il server può mostrare a ciascun ruolo solo i tool consentiti, così il modello non può nemmeno tentare ciò che non è permesso;
- gli errori dei tool hanno una forma comune (`IsError`, codice, messaggio), che il modello può leggere e usare per correggersi.

Anche la specifica prevede che l'host ottenga il consenso esplicito dell'utente prima di invocare un tool: è il fondamento della conferma per le scritture. [3][4]

### 1.4 Modelli locali

Il modello usato è eseguito in locale con Ollama (`ornith-1.5:9b`, circa 9 miliardi di parametri). La scelta evita dati verso l'esterno e costi per richiesta, ma impone un contesto limitato (qui 32.768 token), minore affidabilità sulle richieste complesse e latenza legata alla macchina. Questi limiti entrano nella valutazione (fase 5). Il modello è dietro l'interfaccia `ILlmProvider`, quindi un modello ospitato (per esempio Vertex AI) potrà sostituirlo senza toccare il ciclo: è indicato come sviluppo futuro.

## 2. Contesto applicativo

### 2.1 L'organizzazione

L'organizzazione è fittizia: una piccola o media impresa che esegue la manutenzione di impianti elettrici e idraulici presso clienti privati e aziende. Non rappresenta alcun datore di lavoro reale e tutti i dati sono generati con un seme fisso. Il suo sistema informativo è un CRM che tiene insieme:

- **clienti** e relative **sedi**;
- **impianti** installati nelle sedi, con periodicità dei controlli;
- **contratti** di manutenzione, con scadenza e rinnovo;
- **interventi** (ordinari, correttivi, controlli periodici), da programmare nel calendario;
- **tecnici**, con mestiere, competenze, orario di lavoro e assenze;
- **pratiche amministrative** (preventivi, rinnovi, reclami, contestazioni).

I volumi sintetici sono quelli di una PMI: 40 clienti, 60 sedi, 100 impianti, 8 tecnici, 25 contratti, 150 interventi, 30 pratiche.

### 2.2 Il processo scelto

Il processo è la **pianificazione degli interventi** e la **gestione amministrativa dei contratti e delle pratiche**, svolte da due ruoli:

- il **Pianificatore** cerca i clienti, guarda i controlli periodici in scadenza, verifica la disponibilità dei tecnici, crea, programma e sposta gli interventi;
- l'**Amministrazione** consulta contratti e pratiche, rinnova i contratti in scadenza e apre pratiche.

Il lavoro non è banale perché le richieste si scontrano con regole che chi pianifica deve ricordare e controllare a mano:

- un tecnico non può avere due interventi sovrapposti;
- il tecnico deve avere la competenza richiesta dall'impianto (elettrica o idraulica);
- l'intervento deve cadere in orario di lavoro e fuori dalle assenze;
- non si programma oltre la scadenza del controllo periodico;
- su un contratto scaduto non si crea un intervento;
- un intervento completato o annullato non si sposta.

Nel progetto queste sei regole stanno nei service, non nel modello e non nell'interfaccia.

### 2.3 Perché un agente può migliorare il processo

Oggi, in un CRM tradizionale, una richiesta come «sposta l'intervento di Rossi a martedì mattina con un tecnico elettricista libero» richiede più schermate: cercare il cliente, trovare l'intervento, controllare il calendario dei tecnici, verificare le assenze, modificare. Un agente può:

- **tradurre una richiesta in linguaggio naturale in una sequenza di operazioni** (cercare, leggere, controllare la disponibilità, proporre), riducendo i passaggi manuali;
- **spiegare l'esito** in italiano, anche quando una regola rifiuta l'operazione (per esempio «il tecnico non ha la competenza»), invece di un codice d'errore;
- **chiedere chiarimenti** quando la richiesta è ambigua, anziché indovinare.

Un agente introduce però rischi che il progetto affronta in modo esplicito, ed è questo il motivo per cui l'harness è parte centrale del lavoro:

| Rischio | Contromisura nel progetto |
|---|---|
| Il modello sbaglia e modifica dati | Ogni scrittura richiede la conferma dell'utente; senza conferma non parte |
| Il modello fa più di quanto il ruolo permetta | Il server non espone i tool non consentiti al ruolo |
| Il modello si blocca o ripete le chiamate | Massimo 8 iterazioni, arresto esplicito |
| Un tool fallisce | Esito classificato e restituito al modello; l'agente non inventa il risultato |
| Non si capisce cosa è successo | Log strutturato di ogni passo, con parametri, risultati e token |
| Il costo cresce senza controllo | Token misurati per scenario, stima di costo di esercizio |

### 2.4 Cosa il progetto non pretende

Per non sovrastimare i risultati: l'organizzazione e i dati sono sintetici; la valutazione usa un solo modello locale e una ripetizione per scenario; non c'è stata prova con utenti reali; non c'è autenticazione vera (il ruolo è simulato con un'intestazione HTTP). Questi limiti tornano nella sezione sulla valutazione.

## Note per la revisione

- Sezione 1: riferimenti inseriti da `bibliografia.md`; controllare che ogni numero citato corrisponda alla voce giusta quando si fa l'impaginazione.
- Sezione 2.3: i vantaggi sono ipotesi motivate dalla struttura del processo, non misure. I benefici attesi per l'impresa (tempi, errori evitati, carico sull'amministrazione) vanno nella sezione «Campi di applicazione», con lo stesso cautela.
- Lunghezza: il limite del template non è ancora noto (chiarimenti al docente); questa bozza è la versione estesa.
