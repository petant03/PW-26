using System.ComponentModel;
using Crm.McpServer.Roles;
using Crm.Services.Customers;
using Crm.Shared;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Crm.McpServer.Tools;

[McpServerToolType]
public class CustomerTools(ICustomerService customers)
{
    [McpServerTool(Name = "search_customers", ReadOnly = true, Idempotent = true)]
    [Description("Search customers by a fragment of their name (case-insensitive, at least 2 characters). Returns id, name, type, email and phone, sorted by name.")]
    [AllowedRoles(UserRole.Planner, UserRole.Administration)]
    public async Task<CallToolResult> SearchCustomers(
        [Description("Fragment of the customer name, e.g. 'rossi' or 'condominio'.")] string query,
        [Description("Maximum number of customers to return (default 20, max 50).")] int max_results = CustomerService.DefaultMaxResults,
        CancellationToken cancellationToken = default) =>
        ToolResults.From(await customers.SearchAsync(query, max_results, cancellationToken));
}
