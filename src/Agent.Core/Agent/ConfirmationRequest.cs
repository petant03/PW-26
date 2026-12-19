namespace Agent.Core.Agent;

/// <summary>Ciò che l'utente vede prima di approvare una scrittura.</summary>
public sealed record ConfirmationRequest(string ToolName, string ArgumentsJson, string Description);
