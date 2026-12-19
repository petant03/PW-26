using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crm.McpServer.Tools;

/// <summary>Istanti verso il modello in UTC e senza frazioni ("2026-10-26T09:00:00Z"): 5 caratteri in meno di quelli predefiniti, ripetuti per ogni data di ogni elemento.</summary>
public sealed class CompactDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDateTimeOffset();

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture));
}
