using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Crm.Models;
using ModelContextProtocol.Protocol;

namespace Crm.McpServer.Tools;

/// <summary>Conversione degli argomenti testuali dei tool, con errori che elencano i valori ammessi.</summary>
public static class ToolArgs
{
    /// <summary>Un valore assente o vuoto dà <c>null</c> e successo.</summary>
    public static bool TryParseEnum<T>(string? raw, string parameter, out T? value, [NotNullWhen(false)] out CallToolResult? error) where T : struct, Enum
    {
        value = null;
        error = null;
        if (string.IsNullOrWhiteSpace(raw)) return true;

        var match = Enum.GetNames<T>().FirstOrDefault(n => string.Equals(n, raw.Trim(), StringComparison.OrdinalIgnoreCase));
        if (match is not null)
        {
            value = Enum.Parse<T>(match);
            return true;
        }
        error = ToolResults.Error(ErrorCode.ValidationError,
            $"Parameter '{parameter}' has an unknown value '{raw}'. Valid values: {string.Join(", ", Enum.GetNames<T>())}.");
        return false;
    }

    /// <summary>Accetta <c>2026-10-26</c> o <c>2026-10-26T09:00:00Z</c>; senza fuso orario vale UTC.</summary>
    public static bool TryParseInstant(string? raw, string parameter, out DateTimeOffset? value, [NotNullWhen(false)] out CallToolResult? error)
    {
        value = null;
        error = null;
        if (string.IsNullOrWhiteSpace(raw)) return true;

        if (DateTimeOffset.TryParse(raw.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
        {
            value = parsed;
            return true;
        }
        error = ToolResults.Error(ErrorCode.ValidationError,
            $"Parameter '{parameter}' must be an ISO 8601 date or date-time such as '2026-10-26' or '2026-10-26T09:00:00Z', but got '{raw}'.");
        return false;
    }

    /// <summary>Solo la data, nel formato <c>yyyy-MM-dd</c>.</summary>
    public static bool TryParseDate(string? raw, string parameter, out DateOnly value, [NotNullWhen(false)] out CallToolResult? error)
    {
        error = null;
        if (DateOnly.TryParseExact(raw?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            return true;
        error = ToolResults.Error(ErrorCode.ValidationError,
            $"Parameter '{parameter}' must be a date in the format yyyy-MM-dd, such as '2026-10-26', but got '{raw}'.");
        return false;
    }

    public static bool TryParseRequiredEnum<T>(string? raw, string parameter, out T value, [NotNullWhen(false)] out CallToolResult? error) where T : struct, Enum
    {
        value = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            error = ToolResults.Error(ErrorCode.ValidationError, $"Parameter '{parameter}' is required. Valid values: {string.Join(", ", Enum.GetNames<T>())}.");
            return false;
        }
        if (!TryParseEnum<T>(raw, parameter, out var parsed, out error)) return false;
        value = parsed!.Value;
        return true;
    }

    public static bool TryParseRequiredInstant(string? raw, string parameter, out DateTimeOffset value, [NotNullWhen(false)] out CallToolResult? error)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(raw))
        {
            error = ToolResults.Error(ErrorCode.ValidationError, $"Parameter '{parameter}' is required: an ISO 8601 date or date-time such as '2026-10-26T09:00:00Z'.");
            return false;
        }
        if (!TryParseInstant(raw, parameter, out var parsed, out error)) return false;
        value = parsed!.Value;
        return true;
    }
}