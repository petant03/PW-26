namespace Crm.McpServer;

/// <summary>Impostazioni della sezione <c>Crm</c> di <c>appsettings.json</c>.</summary>
public sealed class ServerSettings
{
    public const string SectionName = "Crm";

    public string ConnectionString { get; set; } = "Data Source=crm.db";

    /// <summary>"Oggi" della simulazione; se nullo si usa l'orologio di sistema.</summary>
    public DateTimeOffset? SimulatedNow { get; set; }

    /// <summary>Applica le migrazioni e popola il database se è vuoto, all'avvio.</summary>
    public bool SeedOnStartup { get; set; } = true;

    /// <summary>Intestazione HTTP che porta il ruolo simulato (<c>Planner</c> o <c>Administration</c>).</summary>
    public string RoleHeader { get; set; } = "X-Role";
}
