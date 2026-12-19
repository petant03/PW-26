namespace Agent.Core.Llm;

/// <summary>Cronologia completa più i tool disponibili in questo turno.</summary>
public sealed record LlmRequest(IReadOnlyList<ChatMessage> Messages, IReadOnlyList<ToolDefinition> Tools)
{
    public LlmOptions Options { get; init; } = new();
}
