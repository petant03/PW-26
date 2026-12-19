namespace Crm.McpServer;

/// <summary>Orologio fermo: rende riproducibili scadenze, disponibilità e scenari.</summary>
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
