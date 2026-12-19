using System.Text.Json;

namespace Agent.Core.Llm;

/// <summary>Tool offerto al modello, con lo schema JSON dei parametri.</summary>
public sealed record ToolDefinition(string Name, string Description, JsonElement InputSchema);
