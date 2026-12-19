using Agent.Core.Llm;

namespace Agent.Core.Mcp;

/// <summary>Tool esposto dal server: la definizione per il modello più ciò che serve al ciclo per decidere se chiedere conferma.</summary>
/// <param name="IsReadOnly">Vero solo se il server dichiara esplicitamente <c>readOnlyHint = true</c>; in ogni altro caso si chiede conferma.</param>
public sealed record McpToolDescriptor(ToolDefinition Definition, bool IsReadOnly);
