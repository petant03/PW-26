# Schema ER

Due database SQLite distinti: quello di **business** (il CRM sintetico) e quello dei **log** dell'agente. Sorgente Mermaid; le colonne di audit (`CreatedUtc`, `UpdatedUtc`) sono in ogni tabella di business e sono omesse dal disegno.

## Database di business (`crm.db`, `Crm.Data`)

```mermaid
erDiagram
    Customer ||--o{ Site : "ha sedi"
    Customer ||--o{ Contract : "stipula"
    Customer ||--o{ Practice : "ha pratiche"
    Site ||--o{ Plant : "contiene impianti"
    Contract |o--o{ Plant : "copre"
    Contract |o--o{ Intervention : "origina"
    Plant ||--o{ Intervention : "riceve"
    Skill ||--o{ Intervention : "richiesta da"
    Technician |o--o{ Intervention : "esegue"
    Technician ||--o{ TechnicianAbsence : "ha assenze"
    Technician ||--o{ TechnicianSkill : "possiede"
    Skill ||--o{ TechnicianSkill : "posseduta da"
    Intervention ||--o{ InterventionNote : "ha note"

    Customer {
        int Id PK
        string Name
        string Type "Private, Company, Condominium"
        string Email
        string Phone
    }
    Site {
        int Id PK
        int CustomerId FK
        string Address
        string City
    }
    Contract {
        int Id PK
        int CustomerId FK
        string Type "Ordinary, Extraordinary, OnCall"
        date StartDate
        date EndDate
        string Status "Active, Expired, Cancelled"
        int ResponseSlaHours
        decimal AnnualFee
    }
    Plant {
        int Id PK
        int SiteId FK
        int ContractId FK "nullable"
        string Type "Electrical, Plumbing"
        string Description
        date LastCheckDate "nullable"
        date NextCheckDue "nullable"
    }
    Intervention {
        int Id PK
        int PlantId FK
        int ContractId FK "nullable"
        string Type "Scheduled, Fault, Inspection"
        string Priority "Low, Normal, High, Urgent"
        string Status "Requested, Planned, InProgress, Completed, Cancelled"
        int RequiredSkillId FK
        int EstimatedMinutes
        datetime ExpirationDate
        datetime ScheduledStart "nullable"
        datetime ScheduledEnd "nullable"
        int TechnicianId FK "nullable"
        string Description
    }
    InterventionNote {
        int Id PK
        int InterventionId FK
        string AuthorRole
        string Text
    }
    Technician {
        int Id PK
        string FullName
        time WorkStart
        time WorkEnd
        bool IsActive
    }
    TechnicianAbsence {
        int Id PK
        int TechnicianId FK
        datetime From
        datetime To
        string Reason
    }
    Skill {
        int Id PK
        string Name "Elettrica, Idraulica"
    }
    TechnicianSkill {
        int Id PK
        int TechnicianId FK
        int SkillId FK
    }
    Practice {
        int Id PK
        int CustomerId FK
        string Type "Quote, Renewal, Complaint, Dispute"
        string Status "Open, InProgress, Closed"
        datetime OpenedAt
        datetime ExpirationDate
        string Description
    }
```

Scelte da ricordare: gli enum sono salvati come testo (leggibili nei dati e nei log); `TechnicianSkill` è una tabella di associazione con chiave propria (eredita da `BaseIdEntity`); `Intervention` ha un `ContractId` opzionale oltre a `PlantId` (un intervento può non essere coperto da contratto); gli orari sono in UTC.

## Database dei log (`logs.db`, `Agent.Core.Logging`)

Separato dal business: i log non si mescolano ai dati del CRM e si possono cancellare senza toccarli. Una sola tabella `Logs`, con tre tipi di riga.

```mermaid
erDiagram
    Logs {
        int Id PK
        string RunId "una richiesta dell'utente"
        string SessionId "una conversazione"
        datetime TimestampUtc
        string Kind "Run, Model, Tool"
        int Iteration "giro del ciclo"
        string Role "Planner, Administration"
        string Name "modello o tool"
        string Outcome "esito"
        string Arguments "parametri del tool"
        string Content "risposta o risultato"
        string Reasoning "ragionamento del modello"
        int PromptTokens
        int CompletionTokens
        int DurationMs
        bool NeededConfirmation
    }
```

Le righe `Run` riassumono la richiesta (esito, token totali, durata), le `Model` una chiamata al modello, le `Tool` una chiamata a un tool (con parametri, risultato e se è servita la conferma). `RunId` le raggruppa; `SessionId` raggruppa le richieste di una conversazione.
