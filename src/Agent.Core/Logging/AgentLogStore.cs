using Agent.Core.Agent;
using Microsoft.EntityFrameworkCore;

namespace Agent.Core.Logging;

/// <summary>Scrive e legge i log dell'agente nel file SQLite dedicato.</summary>
public sealed class AgentLogStore(string connectionString)
{
    private readonly DbContextOptions<LogsDbContext> _options =
        new DbContextOptionsBuilder<LogsDbContext>().UseSqlite(connectionString).Options;

    /// <summary>Crea il file e la tabella se mancano. Niente migrazioni: i log sono usa e getta e lo schema è una tabella sola.</summary>
    public async Task EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        await using var db = new LogsDbContext(_options);
        await db.Database.EnsureCreatedAsync(cancellationToken);
    }

    /// <summary>Scrive in un colpo solo la riga della richiesta e quelle di ogni passo.</summary>
    public async Task WriteRunAsync(AgentRunInfo info, AgentRunResult result, CancellationToken cancellationToken = default)
    {
        Log New(string kind, int iteration, DateTimeOffset at) => new()
        {
            RunId = info.RunId, SessionId = info.SessionId, Role = info.Role, Kind = kind, Iteration = iteration, TimestampUtc = at
        };

        var rows = new List<Log>
        {
            With(New(LogKinds.Run, 0, result.StartedAt), l =>
            {
                l.Name = info.ModelName;
                l.Outcome = result.StopReason.ToString();
                l.Content = info.UserMessage;
                l.Reasoning = result.Error;
                l.PromptTokens = result.TotalUsage.PromptTokens;
                l.CompletionTokens = result.TotalUsage.CompletionTokens;
                l.DurationMs = (int)result.Duration.TotalMilliseconds;
            })
        };
        foreach (var step in result.Steps)
            rows.Add(step switch
            {
                ModelStep m => With(New(LogKinds.Model, m.Iteration, m.At), l =>
                {
                    l.Name = info.ModelName;
                    l.Outcome = m.FinishReason.ToString();
                    l.Content = m.Content;
                    l.Reasoning = m.Reasoning;
                    l.PromptTokens = m.Usage.PromptTokens;
                    l.CompletionTokens = m.Usage.CompletionTokens;
                    l.DurationMs = (int)m.Duration.TotalMilliseconds;
                }),
                ToolStep t => With(New(LogKinds.Tool, t.Iteration, t.At), l =>
                {
                    l.Name = t.ToolName;
                    l.Outcome = t.Outcome.ToString();
                    l.Arguments = t.ArgumentsJson;
                    l.Content = t.Result;
                    l.NeededConfirmation = t.NeededConfirmation;
                    l.DurationMs = (int)t.Duration.TotalMilliseconds;
                }),
                _ => throw new InvalidOperationException($"Unknown step type {step.GetType().Name}.")
            });

        await using var db = new LogsDbContext(_options);
        db.Logs.AddRange(rows);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Le righe di una conversazione (o di tutte), nell'ordine in cui sono state scritte.</summary>
    public async Task<IReadOnlyList<Log>> ReadAsync(string? sessionId = null, CancellationToken cancellationToken = default)
    {
        await using var db = new LogsDbContext(_options);
        var query = db.Logs.AsNoTracking();
        if (sessionId is not null) query = query.Where(l => l.SessionId == sessionId);
        return await query.OrderBy(l => l.Id).ToListAsync(cancellationToken);
    }

    private static Log With(Log log, Action<Log> fill)
    {
        fill(log);
        return log;
    }
}
