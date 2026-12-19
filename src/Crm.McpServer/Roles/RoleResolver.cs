using Crm.Shared;

namespace Crm.McpServer.Roles;

public static class RoleResolver
{
    public static bool TryGetRole(HttpContext context, string headerName, out UserRole role)
    {
        role = default;
        var raw = context.Request.Headers[headerName].ToString();
        // Only role names: Enum.TryParse would also accept numbers such as "1"
        var name = Enum.GetNames<UserRole>().FirstOrDefault(n => string.Equals(n, raw, StringComparison.OrdinalIgnoreCase));
        return name is not null && Enum.TryParse(name, out role);
    }
}
