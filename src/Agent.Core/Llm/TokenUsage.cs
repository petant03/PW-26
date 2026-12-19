namespace Agent.Core.Llm;

/// <summary>Token consumati da una chiamata al modello.</summary>
public sealed record TokenUsage(int PromptTokens, int CompletionTokens)
{
    public int Total => PromptTokens + CompletionTokens;
}
