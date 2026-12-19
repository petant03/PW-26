namespace Web.App.Settings;

/// <summary>Impostazioni dell'agente (sezione <c>Agent</c> di appsettings): dove sono il server MCP e il modello.</summary>
public sealed class AgentSettings
{
    public const string SectionName = "Agent";

    public string McpEndpoint { get; set; } = "http://localhost:5277/mcp";

    public string OllamaBaseUrl { get; set; } = "http://localhost:11434";

    public string Model { get; set; } = "ornith-1.5:9b";

    /// <summary>Ragionamento del modello: <c>null</c> = predefinito del modello, <c>false</c> = spento (meno token). Da misurare nella fase 5.</summary>
    public bool? Think { get; set; }

    /// <summary>File SQLite dei log dell'agente, separato dal database di business.</summary>
    public string LogsConnectionString { get; set; } = "Data Source=agent-logs.db";

    /// <summary>
    /// Database del CRM per il calendario: lo stesso file del server MCP (che lo crea e lo popola), aperto in sola lettura.
    /// Il percorso è relativo alla cartella di <c>Web.App</c>.
    /// </summary>
    public string CrmConnectionString { get; set; } = "Data Source=../Crm.McpServer/crm.db;Mode=ReadOnly";

    /// <summary>"Oggi" per il prompt: deve coincidere con quello del server MCP (<c>Crm:SimulatedNow</c>), altrimenti il modello calcola le date su un giorno diverso.</summary>
    public DateTimeOffset SimulatedNow { get; set; } = new(2026, 10, 23, 8, 0, 0, TimeSpan.Zero);
}
