using Crm.Shared;

namespace Crm.McpServer.Roles;

/// <summary>Ruoli che possono vedere e chiamare il tool. Un tool senza questo attributo non è esposto a nessuno.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AllowedRolesAttribute(params UserRole[] roles) : Attribute
{
    public IReadOnlyList<UserRole> Roles { get; } = roles;
}
