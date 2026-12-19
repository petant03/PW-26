using Crm.McpServer;
using Crm.McpServer.Roles;
using Crm.McpServer.Tools;
using Crm.Models;
using ModelContextProtocol.Server;
using Crm.Services;
using Crm.Services.Database;

var builder = WebApplication.CreateBuilder(args);

var settings = builder.Configuration.GetSection(ServerSettings.SectionName).Get<ServerSettings>() ?? new ServerSettings();
builder.Services.AddSingleton(settings);

// Fixed clock = reproducible deadlines and scenarios; registered before AddCrmServices, which only adds the system clock if none exists
builder.Services.AddSingleton<TimeProvider>(settings.SimulatedNow is { } simulatedNow ? new FixedTimeProvider(simulatedNow) : TimeProvider.System);
builder.Services.AddCrmServices(settings.ConnectionString);

builder.Services
    .AddMcpServer()
    .WithHttpTransport(options =>
    {
        // Every request is self-contained: the role comes from the header each time and no per-session state is kept
        options.Stateless = true;
        options.ConfigureSessionOptions = (context, sessionOptions, _) =>
        {
            RoleToolFilter.Apply(context, sessionOptions, settings.RoleHeader);
            return Task.CompletedTask;
        };
    })
    .WithToolsFromAssembly()
    .WithRequestFilters(filters => filters.AddCallToolFilter(next => async (context, cancellationToken) =>
    {
        // Reject bad arguments with an error the model can act on (the SDK's own message is generic)
        if (context.MatchedPrimitive is McpServerTool tool)
        {
            var problem = ToolArgumentValidator.Validate(tool.ProtocolTool.InputSchema, context.Params?.Arguments);
            if (problem is not null)
                return ToolResults.Error(ErrorCode.ValidationError, problem);
        }
        return await next(context, cancellationToken);
    }));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<ICrmDatabaseInitializer>();
    await initializer.MigrateAsync();
    if (settings.SeedOnStartup)
        await initializer.SeedSyntheticDataIfEmptyAsync(scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow());
}

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.UseWhen(context => context.Request.Path.StartsWithSegments("/mcp"), branch => branch.Use(async (context, next) =>
{
    if (!RoleResolver.TryGetRole(context, settings.RoleHeader, out _))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new
        {
            error = "INVALID_ROLE",
            message = $"The '{settings.RoleHeader}' header is missing or invalid. Valid roles: {string.Join(", ", Enum.GetNames<Crm.Shared.UserRole>())}."
        });
        return;
    }
    await next();
}));
app.MapMcp("/mcp");

app.Run();

/// <summary>Reso pubblico per i test di integrazione.</summary>
public partial class Program;
