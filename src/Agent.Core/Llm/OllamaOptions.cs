namespace Agent.Core.Llm;

/// <summary>Impostazioni dell'adattatore Ollama.</summary>
public sealed class OllamaOptions
{
    public string BaseUrl { get; set; } = "http://localhost:11434";

    public string Model { get; set; } = "ornith-1.5:9b";

    /// <summary>Finestra di contesto richiesta: senza, Ollama usa un valore predefinito piccolo e taglia la cronologia in silenzio.</summary>
    public int ContextTokens { get; set; } = 32768;
}
