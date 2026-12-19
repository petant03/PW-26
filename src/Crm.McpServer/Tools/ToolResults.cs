using Crm.Models;
using ModelContextProtocol.Protocol;

namespace Crm.McpServer.Tools;

/// <summary>Esiti dei tool: JSON compatto in caso di successo, <c>{"error": CODE, "message": ...}</c> con <c>IsError</c> in caso di errore.</summary>
public static class ToolResults
{
    public static CallToolResult Ok<T>(T value) => new() { Content = [new TextContentBlock { Text = ToolJson.Serialize(value) }] };

    public static CallToolResult Error(ErrorCode code, string message) =>
        new()
        {
            IsError = true,
            Content = [new TextContentBlock { Text = ToolJson.Serialize(new { error = code.ToWireCode(), message }) }]
        };

    public static CallToolResult From<T>(ServiceResult<T> result) =>
        result.IsSuccess ? Ok(result.Value) : Error(result.Error!.Code, result.Error.Message);
}
