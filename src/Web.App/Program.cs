using Agent.Core.Logging;
using Crm.Services;
using Microsoft.Extensions.Options;
using MudBlazor.Services;
using Web.App.Components;
using Web.App.Services;
using Web.App.Settings;
using Web.App.State;
using Web.App.ViewModels;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddMudServices();

builder.Services.Configure<AgentSettings>(builder.Configuration.GetSection(AgentSettings.SectionName));
builder.Services.AddScoped<SessionState>();
builder.Services.AddScoped<ToolCatalog>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHttpClient(AgentRunner.OllamaClientName, client => client.Timeout = TimeSpan.FromMinutes(5));
builder.Services.AddSingleton(sp => new AgentLogStore(sp.GetRequiredService<IOptions<AgentSettings>>().Value.LogsConnectionString));
builder.Services.AddSingleton<IAgentRunner, AgentRunner>();
builder.Services.AddScoped<ChatViewModel>();

// The calendar reads the CRM straight from the services; writes only happen through the MCP server, with confirmation
var crmConnectionString = builder.Configuration.GetSection(AgentSettings.SectionName).Get<AgentSettings>()?.CrmConnectionString
                          ?? new AgentSettings().CrmConnectionString;
builder.Services.AddCrmServices(crmConnectionString);
builder.Services.AddScoped<CalendarViewModel>();

var app = builder.Build();

await app.Services.GetRequiredService<AgentLogStore>().EnsureCreatedAsync();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
