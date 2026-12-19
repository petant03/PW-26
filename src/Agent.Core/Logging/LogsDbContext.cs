using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Agent.Core.Logging;

/// <summary>Database dei log dell'agente: un file SQLite a parte, separato dai dati di business.</summary>
public class LogsDbContext(DbContextOptions<LogsDbContext> options) : DbContext(options)
{
    public DbSet<Log> Logs => Set<Log>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // As in the business database: SQLite cannot sort or compare DateTimeOffset, so it is stored as UTC ticks
        var ticks = new ValueConverter<DateTimeOffset, long>(v => v.UtcTicks, v => new DateTimeOffset(v, TimeSpan.Zero));

        modelBuilder.Entity<Log>(entity =>
        {
            entity.ToTable("Logs");
            entity.Property(l => l.TimestampUtc).HasConversion(ticks);
            entity.Property(l => l.RunId).HasMaxLength(32);
            entity.Property(l => l.SessionId).HasMaxLength(64);
            entity.Property(l => l.Kind).HasMaxLength(16);
            entity.HasIndex(l => l.RunId);
            entity.HasIndex(l => l.SessionId);
        });
    }
}
