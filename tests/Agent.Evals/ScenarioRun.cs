using Agent.Core.Agent;
using Agent.Core.Llm;

namespace Agent.Evals;

/// <summary>Che cosa è successo eseguendo uno scenario una volta.</summary>
public sealed class ScenarioRun
{
    public required Scenario Scenario { get; init; }
    public required int Repetition { get; init; }
    public required string Model { get; init; }
    public required string Thinking { get; init; }

    /// <summary>Un risultato per ogni richiesta dell'utente (la maggior parte degli scenari ne ha una).</summary>
    public List<AgentRunResult> Results { get; } = [];

    public List<(string Description, bool Passed)> CheckResults { get; } = [];

    /// <summary>Guasto fuori dal ciclo (server non raggiungibile, modello spento): lo scenario non è valutabile.</summary>
    public string? InfrastructureError { get; set; }

    public AgentRunResult LastResult => Results[^1];

    public IReadOnlyList<ToolStep> Tools => Results.SelectMany(r => r.Steps).OfType<ToolStep>().ToList();

    public TokenUsage Usage => new(Results.Sum(r => r.TotalUsage.PromptTokens), Results.Sum(r => r.TotalUsage.CompletionTokens));

    public TimeSpan Duration => TimeSpan.FromTicks(Results.Sum(r => r.Duration.Ticks));

    public bool Passed => InfrastructureError is null && CheckResults.All(c => c.Passed);
}
