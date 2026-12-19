using Crm.Shared;
using ModelContextProtocol.Server;

namespace Crm.McpServer.Roles;

/// <summary>Toglie dalla sessione i tool che il ruolo non può usare; chiamarli dà "Unknown tool".</summary>
public static class RoleToolFilter
{
    public static void Apply(HttpContext context, McpServerOptions options, string headerName)
    {
        var tools = options.ToolCollection;
        if (tools is null) return;

        var allowed = RoleResolver.TryGetRole(context, headerName, out var role) ? role : (UserRole?)null;
        foreach (var tool in tools.ToList())
            if (allowed is null || !IsAllowed(tool, allowed.Value))
                tools.Remove(tool);
    }

    public static bool IsAllowed(McpServerTool tool, UserRole role) =>
        tool.Metadata.OfType<AllowedRolesAttribute>().Any(a => a.Roles.Contains(role));
}
