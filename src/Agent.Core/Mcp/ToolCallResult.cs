namespace Agent.Core.Mcp;

/// <summary>Risultato di una chiamata: il testo è sempre pronto per tornare al modello, anche in caso di errore.</summary>
public sealed record ToolCallResult(ToolOutcome Outcome, string Content)
{
    public bool IsSuccess => Outcome == ToolOutcome.Success;
}
