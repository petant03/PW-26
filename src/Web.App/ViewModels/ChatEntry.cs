using Agent.Core.Agent;
using Agent.Core.Llm;

namespace Web.App.ViewModels;

/// <summary>Una riga della conversazione: un messaggio, un tool eseguito, un avviso o un errore.</summary>
public sealed record ChatEntry(ChatEntryKind Kind, string Text)
{
    /// <summary>Solo per le righe di tipo <see cref="ChatEntryKind.Tool"/>.</summary>
    public ToolStep? Tool { get; init; }

    /// <summary>Solo per le risposte: token e durata dell'intera richiesta.</summary>
    public TokenUsage? Usage { get; init; }

    public TimeSpan? Duration { get; init; }

    public static ChatEntry User(string text) => new(ChatEntryKind.User, text);

    public static ChatEntry Assistant(string text, TokenUsage usage, TimeSpan duration) =>
        new(ChatEntryKind.Assistant, text) { Usage = usage, Duration = duration };

    public static ChatEntry ForTool(ToolStep step) => new(ChatEntryKind.Tool, step.ToolName) { Tool = step };

    public static ChatEntry Notice(string text) => new(ChatEntryKind.Notice, text);

    public static ChatEntry Error(string text) => new(ChatEntryKind.Error, text);
}
