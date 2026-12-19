using Agent.Core.Logging;

namespace Web.App.ViewModels;

/// <summary>Una richiesta dell'utente con i passi (modello e tool) che ha prodotto.</summary>
public sealed record LogRun(Log Run, IReadOnlyList<Log> Steps)
{
    public int ToolCalls => Steps.Count(s => s.Kind == LogKinds.Tool);

    public bool NeededConfirmation => Steps.Any(s => s.NeededConfirmation);

    /// <summary>Raggruppa le righe per richiesta, dalla più recente; i passi restano nell'ordine di scrittura.</summary>
    public static IReadOnlyList<LogRun> Group(IEnumerable<Log> rows)
    {
        var byRun = rows.GroupBy(l => l.RunId).ToList();
        return byRun
            .Select(g => (Run: g.FirstOrDefault(l => l.Kind == LogKinds.Run), Steps: g.Where(l => l.Kind != LogKinds.Run).OrderBy(l => l.Id).ToList()))
            .Where(x => x.Run is not null)
            .Select(x => new LogRun(x.Run!, x.Steps))
            .OrderByDescending(r => r.Run.Id)
            .ToList();
    }
}
