# Bibliografia

Ogni fonte è stata aperta e controllata il 2 novembre 2026 (titolo, autori, data o versione letti dalla pagina, non dalla memoria). Le pagine web cambiano: la data indica quando sono state consultate. Numeri tra parentesi quadre = riferimenti da usare nel testo del report.

## Articoli scientifici

**[1]** Yao, S., Zhao, J., Yu, D., Du, N., Shafran, I., Narasimhan, K., Cao, Y. *ReAct: Synergizing Reasoning and Acting in Language Models*. arXiv:2210.03629, prima versione ottobre 2022; versione finale per ICLR 2023. <https://arxiv.org/abs/2210.03629>
Uso nel report: l'idea di alternare ragionamento e azioni su strumenti esterni, di cui il ciclo agentico del progetto (modello → tool → risultato → modello) è una forma semplice. Il progetto non implementa il metodo ReAct così com'è descritto nell'articolo.

**[2]** Schick, T., Dwivedi-Yu, J., Dessì, R., Raileanu, R., Lomeli, M., Zettlemoyer, L., Cancedda, N., Scialom, T. *Toolformer: Language Models Can Teach Themselves to Use Tools*. arXiv:2302.04761, febbraio 2023. <https://arxiv.org/abs/2302.04761>
Uso nel report: contesto teorico sull'uso di strumenti da parte dei modelli linguistici. Il progetto non addestra il modello: usa il tool calling già presente nel modello.

## Specifiche e documentazione tecnica

**[3]** Model Context Protocol. *Specification*. Pagina «latest» al momento della consultazione, riferita allo schema `2026-07-28`. <https://modelcontextprotocol.io/specification/latest>
Uso nel report: definizione di host, client e server, di tool e dei principi di sicurezza. La specifica dice che l'host deve ottenere il consenso esplicito dell'utente prima di invocare un tool e che le annotazioni dei tool vanno considerate non fidate se il server non è fidato: sono il fondamento della scelta di chiedere conferma per ogni scrittura. **Da controllare:** la versione del protocollo effettivamente negoziata dall'SDK 2.3.0 usato nel progetto può essere diversa da quella della pagina «latest»; verificare prima di scrivere una versione nel report.

**[4]** Model Context Protocol. *C# SDK* (`modelcontextprotocol/csharp-sdk`), SDK ufficiale per server e client MCP, sviluppato in collaborazione con Microsoft, licenza Apache 2.0; pacchetti NuGet `ModelContextProtocol` e `ModelContextProtocol.AspNetCore`. Versione usata nel progetto: 2.3.0. <https://github.com/modelcontextprotocol/csharp-sdk>

**[5]** Ollama. *Tool calling*. <https://docs.ollama.com/capabilities/tool-calling>
Uso nel report: come un modello locale richiede la chiamata di un tool (anche chiamate parallele, cicli a più turni).

**[6]** Ollama. *Thinking*. <https://docs.ollama.com/capabilities/thinking>
Uso nel report: separazione tra ragionamento e risposta finale, e opzione per attivarlo o spegnerlo (usata nel confronto «ragionamento predefinito / spento»).

**[7]** Ollama. *API (introduzione)*. <https://docs.ollama.com/api>

**[8]** Microsoft. *Overview of Entity Framework Core*. Microsoft Learn. <https://learn.microsoft.com/en-us/ef/core/>

**[9]** MudBlazor. *Blazor Component Library*. <https://mudblazor.com/>

## Articoli divulgativi su agenti e harness

**[10]** Erik S., Zhang, B. *Building effective agents*. Anthropic Engineering, 19 dicembre 2024. <https://www.anthropic.com/engineering/building-effective-agents>
Uso nel report: distinzione tra flussi di lavoro e agenti, semplicità del ciclo, importanza della progettazione degli strumenti. La pagina stessa avverte che parte del panorama degli strumenti è cambiato dopo il 2024.

## Fonti ancora da cercare (se servono)

- SQLite (documentazione ufficiale) e Blazor Server (Microsoft Learn): non consultati in questa passata, quindi non citati.
- La traccia chiede una bibliografia «ampia e attuale»: 10 voci sono un minimo ragionevole; un secondo articolo su sicurezza e iniezione di istruzioni negli agenti sarebbe utile per la sezione sui rischi (da cercare e verificare prima di citarlo).
- Il modello `ornith-1.5:9b`: la licenza e lo sviluppatore non sono ancora verificati (voce aperta nella ROADMAP, fase 0); finché non lo sono, nel report si cita solo come «modello locale servito con Ollama».

## Dove citare le fonti nel report

| Sezione | Fonti |
|---|---|
| Contesto teorico: tool calling e agenti | [1], [2], [5], [10] |
| Contesto teorico: MCP | [3], [4] |
| Contesto teorico: modelli locali | [5], [6], [7] |
| Strumenti utilizzati | [4], [7], [8], [9] |
| Scelta della conferma per le scritture | [3] |
