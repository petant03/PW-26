using Crm.Data;
using Crm.Data.Auditing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Crm.Tests.Support;

/// <summary>Database SQLite in memoria con lo schema reale, con l'interceptor di audit e un orologio controllabile.</summary>
public sealed class TestDatabase : IDisposable
{
    public static readonly DateTimeOffset ReferenceNow = new(2026, 10, 23, 8, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public TestDatabase()
    {
        _connection.Open();
        Time = new MutableTimeProvider(ReferenceNow);
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public MutableTimeProvider Time { get; }

    public CrmDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<CrmDbContext>()
            .UseSqlite(_connection)
            .AddInterceptors(new AuditInterceptor(Time))
            .Options);

    public void Dispose() => _connection.Dispose();
}
