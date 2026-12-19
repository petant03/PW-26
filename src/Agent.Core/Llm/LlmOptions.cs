namespace Agent.Core.Llm;

/// <summary>Opzioni di generazione; ogni adattatore ignora quelle che il suo modello non supporta.</summary>
public sealed record LlmOptions
{
    public float Temperature { get; init; }

    /// <summary>Ragionamento del modello: <c>null</c> = predefinito del modello. Costa token, da misurare.</summary>
    public bool? Think { get; init; }

    public int? MaxOutputTokens { get; init; }

    /// <summary>Seme del campionamento: a parità di seme e temperatura l'esito è ripetibile. <c>null</c> = predefinito del fornitore.</summary>
    public int? Seed { get; init; }
}
