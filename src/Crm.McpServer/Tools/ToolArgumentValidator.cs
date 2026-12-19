using System.Text.Json;

namespace Crm.McpServer.Tools;

/// <summary>
/// Controlla gli argomenti di una chiamata contro lo schema dei parametri del tool (piatto: stringhe, interi, numeri, booleani).
/// L'SDK, davanti a un argomento errato, risponde solo "An error occurred invoking...": qui il messaggio dice cosa correggere.
/// </summary>
public static class ToolArgumentValidator
{
    /// <summary>Restituisce il messaggio d'errore, oppure <c>null</c> se gli argomenti sono validi.</summary>
    public static string? Validate(JsonElement inputSchema, IDictionary<string, JsonElement>? arguments)
    {
        var properties = inputSchema.TryGetProperty("properties", out var p) && p.ValueKind == JsonValueKind.Object
            ? p.EnumerateObject().ToDictionary(x => x.Name, x => x.Value)
            : [];
        var required = inputSchema.TryGetProperty("required", out var r) && r.ValueKind == JsonValueKind.Array
            ? r.EnumerateArray().Select(x => x.GetString()!).ToList()
            : [];
        var errors = new List<string>();
        arguments ??= new Dictionary<string, JsonElement>();

        foreach (var name in required)
            if (!arguments.TryGetValue(name, out var value) || value.ValueKind == JsonValueKind.Null)
                errors.Add($"Missing required parameter '{name}' ({TypeLabel(properties[name])}).");

        foreach (var (name, value) in arguments)
        {
            if (!properties.TryGetValue(name, out var schema))
            {
                errors.Add($"Unknown parameter '{name}'. Valid parameters: {(properties.Count == 0 ? "none" : string.Join(", ", properties.Keys))}.");
                continue;
            }
            if (value.ValueKind == JsonValueKind.Null) continue;   // optional parameter sent as null = omitted
            if (!Matches(schema, value))
                errors.Add($"Parameter '{name}' must be {TypeLabel(schema)}, but got {Describe(value)}.");
        }
        return errors.Count == 0 ? null : string.Join(" ", errors);
    }

    private static IEnumerable<string> Types(JsonElement schema)
    {
        if (!schema.TryGetProperty("type", out var type)) return [];
        return type.ValueKind == JsonValueKind.Array
            ? type.EnumerateArray().Select(t => t.GetString()!).Where(t => t != "null")
            : [type.GetString()!];
    }

    private static string TypeLabel(JsonElement schema)
    {
        var types = Types(schema).ToList();
        var label = types.Count == 0 ? "any value" : string.Join(" or ", types.Select(t => t == "integer" ? "an integer" : $"a {t}"));
        return label.Replace("a any", "any");
    }

    private static bool Matches(JsonElement schema, JsonElement value)
    {
        var types = Types(schema).ToList();
        return types.Count == 0 || types.Any(t => t switch
        {
            "string" => value.ValueKind == JsonValueKind.String,
            "integer" => value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out _),
            "number" => value.ValueKind == JsonValueKind.Number,
            "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
            _ => true
        });
    }

    private static string Describe(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => $"the string \"{Truncate(value.GetString()!)}\"",
        JsonValueKind.Number => $"the number {value.GetRawText()}",
        JsonValueKind.True or JsonValueKind.False => "a boolean",
        JsonValueKind.Array => "an array",
        JsonValueKind.Object => "an object",
        _ => value.ValueKind.ToString()
    };

    private static string Truncate(string text) => text.Length <= 30 ? text : text[..30] + "…";
}
