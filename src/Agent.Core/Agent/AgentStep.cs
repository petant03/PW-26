using Agent.Core.Llm;
using Agent.Core.Mcp;

namespace Agent.Core.Agent;

/// <summary>Un passo del ciclo, per il log e per mostrare l'avanzamento.</summary>
public abstract record AgentStep(int Iteration, DateTimeOffset At);

/// <summary>Una chiamata al modello.</summary>
public sealed record ModelStep(
    int Iteration,
    LlmFinishReason FinishReason,
    string Content,
    string? Reasoning,
    int ToolCallCount,
    TokenUsage Usage,
    TimeSpan Duration,
    DateTimeOffset At) : AgentStep(Iteration, At);

/// <summary>Una richiesta di tool: eseguita, fallita, rifiutata dall'utente o saltata.</summary>
public sealed record ToolStep(
    int Iteration,
    string ToolName,
    string ArgumentsJson,
    ToolOutcome Outcome,
    string Result,
    bool NeededConfirmation,
    TimeSpan Duration,
    DateTimeOffset At) : AgentStep(Iteration, At);
