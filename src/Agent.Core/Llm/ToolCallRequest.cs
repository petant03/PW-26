namespace Agent.Core.Llm;

/// <summary>Richiesta del modello di eseguire un tool; gli argomenti restano un testo JSON.</summary>
/// <param name="Id">Identificativo che lega la richiesta al suo risultato (generato dall'adattatore se il fornitore non lo dà).</param>
public sealed record ToolCallRequest(string Id, string Name, string ArgumentsJson);
