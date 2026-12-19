using System.Globalization;
using System.Text.Json;
using Agent.Core.Agent;

namespace Web.App.Confirmation;

/// <summary>
/// Traduce una richiesta di conferma (nome tool + argomenti JSON) in testo per l'utente.
/// Un tool o un parametro sconosciuto non è un errore: si mostra il nome tecnico, così nessuna scrittura resta senza spiegazione.
/// </summary>
public static class ConfirmationPresenter
{
    private sealed record ToolText(string Title, string Effect);

    private static readonly Dictionary<string, ToolText> Tools = new()
    {
        ["create_intervention"] = new("Nuovo intervento", "Crea un intervento in stato «Richiesto», senza tecnico né orario."),
        ["schedule_intervention"] = new("Pianifica intervento", "Assegna un tecnico e un orario a un intervento richiesto: diventa «Pianificato»."),
        ["reschedule_intervention"] = new("Sposta intervento", "Cambia orario (ed eventualmente tecnico) di un intervento già pianificato."),
        ["create_practice"] = new("Nuova pratica", "Apre una pratica per il cliente indicato."),
        ["renew_contract"] = new("Rinnovo contratto", "Allunga la scadenza del contratto e, se indicato, ne cambia il canone annuo.")
    };

    private static readonly Dictionary<string, string> Labels = new()
    {
        ["plant_id"] = "Impianto",
        ["type"] = "Tipo",
        ["expiration_date"] = "Scadenza",
        ["description"] = "Descrizione",
        ["estimated_minutes"] = "Durata stimata (minuti)",
        ["intervention_id"] = "Intervento",
        ["technician_id"] = "Tecnico",
        ["start"] = "Inizio",
        ["new_start"] = "Nuovo inizio",
        ["customer_id"] = "Cliente",
        ["contract_id"] = "Contratto",
        ["months"] = "Mesi da aggiungere",
        ["annual_fee"] = "Nuovo canone annuo (€)"
    };

    public static ConfirmationView Describe(ConfirmationRequest request)
    {
        var text = Tools.GetValueOrDefault(request.ToolName)
                   ?? new ToolText(request.ToolName, "Modifica i dati del gestionale.");
        return new ConfirmationView(text.Title, text.Effect, ReadFields(request.ArgumentsJson));
    }

    private static List<ConfirmationField> ReadFields(string argumentsJson)
    {
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(argumentsJson) ? "{}" : argumentsJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return [new ConfirmationField("Parametri", argumentsJson)];

            return document.RootElement.EnumerateObject()
                .Where(p => p.Value.ValueKind != JsonValueKind.Null)
                .Select(p => new ConfirmationField(Labels.GetValueOrDefault(p.Name, p.Name), FormatValue(p.Value)))
                .ToList();
        }
        catch (JsonException)
        {
            // Arguments that are not JSON still reach the user as they are
            return [new ConfirmationField("Parametri", argumentsJson)];
        }
    }

    private static string FormatValue(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => FormatString(value.GetString() ?? string.Empty),
        JsonValueKind.True => "sì",
        JsonValueKind.False => "no",
        _ => value.GetRawText()
    };

    // Instants are shown as UTC, the same zone the tools use
    private static string FormatString(string text) =>
        text.Contains('T') && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var instant)
            ? instant.UtcDateTime.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) + " UTC"
            : text;
}
