using Agent.Core.Llm;

namespace Agent.Core.Agent;

/// <summary>
/// Accorcia la cronologia prima di ogni richiesta: il contesto del modello è limitato e ogni token costa tempo.
/// Si taglia solo a confine di scambio (a un messaggio dell'utente), così non restano risultati di tool senza la loro richiesta.
/// </summary>
public static class HistoryTrimmer
{
    public const string OmittedToolResult = """{"omitted":"older tool result removed to save space"}""";

    private const int KeepToolResultUpToChars = 200;

    /// <summary>
    /// 1) tiene solo gli ultimi <paramref name="maxTurns"/> scambi; 2) negli scambi più vecchi dell'ultimo svuota i risultati dei tool,
    /// la parte più pesante (le conclusioni restano nelle risposte dell'assistente); 3) se ancora troppo lunga, scarta gli scambi più vecchi.
    /// L'ultimo scambio resta intero: serve per le domande di seguito ("sposta il secondo").
    /// </summary>
    public static IReadOnlyList<ChatMessage> Trim(IReadOnlyList<ChatMessage> history, int maxTurns, int maxEstimatedTokens)
    {
        var turns = SplitIntoTurns(history);
        if (turns.Count > maxTurns)
            turns = turns[^maxTurns..];

        for (var i = 0; i < turns.Count - 1; i++)
            turns[i] = turns[i].Select(DropBulkyToolResult).ToList();

        while (turns.Count > 1 && EstimateTokens(turns.SelectMany(t => t)) > maxEstimatedTokens)
            turns.RemoveAt(0);

        return turns.SelectMany(t => t).ToList();
    }

    /// <summary>Stima grossolana (circa 3 caratteri per token): serve a un tetto prudente, non a un conteggio esatto.</summary>
    public static int EstimateTokens(IEnumerable<ChatMessage> messages) =>
        messages.Sum(m => (m.Content.Length + m.ToolCalls.Sum(c => c.Name.Length + c.ArgumentsJson.Length) + 3) / 3 + 4);

    private static List<List<ChatMessage>> SplitIntoTurns(IReadOnlyList<ChatMessage> history)
    {
        var turns = new List<List<ChatMessage>>();
        foreach (var message in history)
        {
            if (message.Role == ChatRole.User || turns.Count == 0)
                turns.Add([]);
            turns[^1].Add(message);
        }
        return turns;
    }

    private static ChatMessage DropBulkyToolResult(ChatMessage message) =>
        message.Role == ChatRole.Tool && message.Content.Length > KeepToolResultUpToChars
            ? message with { Content = OmittedToolResult }
            : message;
}
