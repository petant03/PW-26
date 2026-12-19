namespace Agent.Core.Llm;

/// <summary>Confine verso il modello: tutto ciò che è specifico di un fornitore resta dentro l'adattatore.</summary>
public interface ILlmProvider
{
    /// <summary>Nome del modello, per log e valutazione.</summary>
    string ModelName { get; }

    /// <summary>Una chiamata completa (senza streaming). I guasti di rete o del fornitore sono eccezioni.</summary>
    Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default);
}
