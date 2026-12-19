# Diagrammi delle classi

Due diagrammi: l'**harness** (`Agent.Core`, che non conosce il CRM) e il **server MCP** con i service (`Crm.McpServer`, `Crm.Services`). Sorgente Mermaid; dei membri sono mostrati solo quelli utili a capire le responsabilità.

## Harness agentico (`Agent.Core`) e interfaccia

Il ciclo dipende da tre interfacce proprie: sostituire il modello, il trasporto verso il server o il modo di chiedere conferma non tocca il ciclo.

```mermaid
classDiagram
    direction LR

    class AgentLoop {
        +RunAsync(history, userMessage, progress) AgentRunResult
        -CallModelAsync()
        -ExecuteAsync(call)
        -ExplainDenialAsync()
    }
    class ILlmProvider {
        <<interface>>
        +ModelName string
        +CompleteAsync(LlmRequest) LlmResponse
    }
    class IMcpToolClient {
        <<interface>>
        +ListToolsAsync() McpToolDescriptor[]
        +CallToolAsync(name, argumentsJson) ToolCallResult
    }
    class IConfirmationHandler {
        <<interface>>
        +ConfirmAsync(ConfirmationRequest) ConfirmationDecision
    }
    class OllamaProvider
    class FakeLlmProvider
    class McpToolClient
    class ConsoleConfirmation
    class ViewModelConfirmation
    class AgentOptions {
        +SystemPrompt
        +MaxIterations = 8
        +MaxHistoryTurns = 6
        +MaxHistoryTokens = 6000
        +MaxToolResultChars = 10000
        +Llm LlmOptions
    }
    class HistoryTrimmer {
        +Trim(history, turns, tokens)$
    }
    class AgentRunResult {
        +StopReason
        +FinalMessage
        +NewMessages
        +Steps AgentStep[]
        +TotalUsage
    }
    class AgentStep {
        <<abstract>>
        +Iteration
    }
    class ModelStep
    class ToolStep {
        +ToolName
        +Outcome ToolOutcome
        +NeededConfirmation
    }
    class AgentLogStore {
        +WriteRunAsync(info, result)
        +ReadAsync(sessionId)
    }
    class ChatViewModel {
        +Entries
        +PendingConfirmation
        +SendAsync()
        +Approve() / Deny()
    }

    AgentLoop --> ILlmProvider
    AgentLoop --> IMcpToolClient
    AgentLoop --> IConfirmationHandler
    AgentLoop --> AgentOptions
    AgentLoop ..> HistoryTrimmer
    AgentLoop ..> AgentRunResult : produce
    AgentRunResult o-- AgentStep
    AgentStep <|-- ModelStep
    AgentStep <|-- ToolStep
    ILlmProvider <|.. OllamaProvider
    ILlmProvider <|.. FakeLlmProvider
    IMcpToolClient <|.. McpToolClient
    IConfirmationHandler <|.. ConsoleConfirmation
    IConfirmationHandler <|.. ViewModelConfirmation
    ChatViewModel *-- ViewModelConfirmation
    ChatViewModel ..> AgentLoop : via AgentRunner
    AgentLogStore ..> AgentRunResult : legge
```

Note di progetto:
- **Nessun framework** per il ciclo: `AgentLoop` è codice scritto a mano (modello → conferma → tool → risultato → modello).
- `FakeLlmProvider` esegue un copione: permette di provare il ciclo senza modello.
- `McpToolClient` usa l'SDK ufficiale MCP; gli errori di tool, di protocollo e il timeout sono **esiti** (`ToolOutcome`), non eccezioni.
- Una scrittura è riconosciuta dal flag `IsReadOnly` che il server dichiara per ogni tool: lo decide il server, non l'agente.

## Server MCP e service (`Crm.McpServer`, `Crm.Services`)

I tool sono sottili: validano il minimo, chiamano un service, traducono il risultato. Le regole di business stanno nei service, che parlano solo con DTO (`Crm.Models`) e restituiscono un `ServiceResult`.

```mermaid
classDiagram
    direction LR

    class RoleResolver {
        +TryGetRole(context, header)$ bool
    }
    class RoleToolFilter {
        +Apply(context, options, header)$
        +IsAllowed(tool, role)$ bool
    }
    class AllowedRolesAttribute {
        +Roles UserRole[]
    }
    class ToolResults {
        +From(ServiceResult~T~)$ CallToolResult
        +Error(code, message)$ CallToolResult
    }

    class InterventionTools {
        list_interventions
        get_intervention
        create_intervention
        schedule_intervention
        reschedule_intervention
    }
    class ContractTools {
        list_contracts
        get_contract_details
        renew_contract
    }
    class PracticeTools {
        list_practices
        create_practice
    }
    class TechnicianTools {
        list_technicians
        get_technician_availability
    }
    class PlantTools {
        list_expiring_plant_checks
    }
    class CustomerTools {
        search_customers
    }

    class IInterventionService {
        <<interface>>
        +ListAsync / GetAsync
        +CreateAsync / ScheduleAsync / RescheduleAsync
    }
    class IContractService {
        <<interface>>
    }
    class IPracticeService {
        <<interface>>
    }
    class ITechnicianService {
        <<interface>>
    }
    class IPlantService {
        <<interface>>
    }
    class ICustomerService {
        <<interface>>
    }
    class InterventionService
    class ServiceResult~T~ {
        +IsSuccess
        +Value
        +Error ServiceError
    }
    class CrmDbContext

    InterventionTools ..> IInterventionService
    ContractTools ..> IContractService
    PracticeTools ..> IPracticeService
    TechnicianTools ..> ITechnicianService
    PlantTools ..> IPlantService
    CustomerTools ..> ICustomerService
    InterventionTools ..> ToolResults
    IInterventionService <|.. InterventionService
    InterventionService ..> ITechnicianService : fasce libere
    InterventionService --> CrmDbContext
    IInterventionService ..> ServiceResult
    InterventionTools ..> AllowedRolesAttribute : annotato
    RoleToolFilter ..> AllowedRolesAttribute : legge
    RoleToolFilter ..> RoleResolver
```

Note di progetto:
- Il **ruolo** arriva nell'intestazione HTTP `X-Role` a ogni richiesta (server senza stato); `RoleToolFilter` toglie dalla sessione i tool non consentiti, quindi per il ruolo non esistono.
- `ToolArgumentValidator` (non disegnato) controlla gli argomenti contro lo schema del tool e risponde con un errore che il modello può correggere, prima di chiamare il tool.
- Le regole di programmazione (competenza, orari, assenze, sovrapposizioni, scadenza, contratto utilizzabile) stanno in `InterventionService` e nei suoi aiutanti, non nei tool.
- `Crm.McpServer` non conosce entità, `Crm.Data` né mapping: vede solo DTO e interfacce dei service.
