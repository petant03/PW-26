namespace Agent.Core.Llm;

/// <summary>Perché il modello ha smesso di generare.</summary>
public enum LlmFinishReason
{
    /// <summary>Risposta completa.</summary>
    Stop,

    /// <summary>Chiede di eseguire uno o più tool.</summary>
    ToolCalls,

    /// <summary>Tagliata per il limite di token in uscita.</summary>
    Length
}
