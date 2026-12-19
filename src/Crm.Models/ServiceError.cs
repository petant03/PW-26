namespace Crm.Models;

/// <summary>Errore di business: codice stabile più un messaggio leggibile dal modello linguistico.</summary>
public sealed record ServiceError(ErrorCode Code, string Message);
