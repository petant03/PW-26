# Diagramma dei casi d'uso

Mermaid non ha un diagramma dei casi d'uso UML: qui è disegnato come flusso con gli attori a sinistra e i casi d'uso come ovali dentro il confine del sistema. Gli attori sono i due ruoli della traccia; il tecnico e il cliente non usano il sistema (ne sono l'oggetto).

```mermaid
flowchart LR
    pl([Pianificatore])
    ad([Amministrazione])

    subgraph sys["Assistente interventi"]
        direction TB
        subgraph rd["Lettura"]
            cu1(["Cercare un cliente"])
            ci1(["Elencare e leggere gli interventi"])
            tc1(["Vedere tecnici e disponibilità"])
            pc1(["Vedere i controlli periodici in scadenza"])
            co1(["Elencare i contratti e i dettagli"])
            pr1(["Elencare le pratiche"])
        end
        subgraph wr["Scrittura"]
            ci2(["Creare un intervento"])
            ci3(["Programmare un intervento"])
            ci4(["Spostare un intervento"])
            co2(["Rinnovare un contratto"])
            pr2(["Aprire una pratica"])
        end
        cf(["Confermare o rifiutare la scrittura"])
        lg(["Consultare log e calendario"])
    end

    pl --- cu1
    pl --- ci1
    pl --- tc1
    pl --- pc1
    pl --- ci2
    pl --- ci3
    pl --- ci4
    pl --- lg
    ad --- cu1
    ad --- ci1
    ad --- co1
    ad --- pr1
    ad --- co2
    ad --- pr2
    ad --- lg
    ci2 -. include .-> cf
    ci3 -. include .-> cf
    ci4 -. include .-> cf
    co2 -. include .-> cf
    pr2 -. include .-> cf
```

Le frecce dagli attori sono associazioni (Mermaid le disegna con la punta): non indicano un flusso di dati.

Regole che il diagramma rende visibili:

- **Permessi per ruolo** (applicati dal server MCP, non dall'agente): il Pianificatore non vede i tool dei contratti e delle pratiche; l'Amministrazione non vede quelli di programmazione. Un tool non consentito non compare nell'elenco.
- **Human-in-the-loop**: ogni caso d'uso di scrittura include «Confermare o rifiutare»; senza conferma la scrittura non parte.
- **Log e calendario** sono letture dell'interfaccia, senza agente: il calendario non scrive mai.
- La matrice completa dei tool per ruolo è in [`../mcp-tools.md`](../mcp-tools.md).
