namespace Agent.Core.Llm;

/// <summary>Messaggio normalizzato, indipendente dal formato di ogni fornitore. Il ragionamento del modello non ne fa parte.</summary>
public sealed record ChatMessage
{
    public required ChatRole Role { get; init; }

    public string Content { get; init; } = string.Empty;

    /// <summary>Solo per i messaggi dell'assistente: tool richiesti, anche più d'uno nello stesso turno.</summary>
    public IReadOnlyList<ToolCallRequest> ToolCalls { get; init; } = [];

    /// <summary>Solo per i messaggi di tipo <see cref="ChatRole.Tool"/>: la richiesta a cui rispondono.</summary>
    public string? ToolCallId { get; init; }

    public string? ToolName { get; init; }

    public static ChatMessage System(string content) => new() { Role = ChatRole.System, Content = content };

    public static ChatMessage User(string content) => new() { Role = ChatRole.User, Content = content };

    public static ChatMessage Assistant(string content, IReadOnlyList<ToolCallRequest>? toolCalls = null) =>
        new() { Role = ChatRole.Assistant, Content = content, ToolCalls = toolCalls ?? [] };

    public static ChatMessage ToolResult(ToolCallRequest call, string content) =>
        new() { Role = ChatRole.Tool, Content = content, ToolCallId = call.Id, ToolName = call.Name };
}
