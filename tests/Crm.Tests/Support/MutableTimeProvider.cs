namespace Crm.Tests.Support;

/// <summary>Orologio di test con ora fissa, spostabile a mano.</summary>
public sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
{
    private DateTimeOffset _now = now;

    public void Advance(TimeSpan delta) => _now += delta;

    public override DateTimeOffset GetUtcNow() => _now;
}
