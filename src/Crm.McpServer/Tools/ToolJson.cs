using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Crm.Models;

namespace Crm.McpServer.Tools;

/// <summary>Serializzazione dei risultati verso il modello linguistico: compatta, con enum testuali e senza campi di audit.</summary>
public static class ToolJson
{
    private static readonly string[] AuditProperties = [nameof(BaseIdModel.CreatedUtc), nameof(BaseIdModel.UpdatedUtc)];

    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(), new CompactDateTimeOffsetConverter() },
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { RemoveAuditFields } }
    };

    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    private static void RemoveAuditFields(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Kind != JsonTypeInfoKind.Object || !typeof(BaseIdModel).IsAssignableFrom(typeInfo.Type)) return;
        for (var i = typeInfo.Properties.Count - 1; i >= 0; i--)
            if (AuditProperties.Any(a => string.Equals(a, typeInfo.Properties[i].Name, StringComparison.OrdinalIgnoreCase)))
                typeInfo.Properties.RemoveAt(i);
    }
}
