using Crm.Shared;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using ModelContextProtocol.Client;

namespace Crm.McpServer.Tests;

/// <summary>Avvia il vero server in memoria su un database SQLite temporaneo, popolato all'avvio.</summary>
public sealed class McpServerFixture : IAsyncLifetime
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "crm-mcp-" + Guid.NewGuid().ToString("N"));
    private WebApplicationFactory<Program> _factory = null!;

    public HttpClient Http { get; private set; } = null!;

    public Task InitializeAsync()
    {
        Directory.CreateDirectory(_directory);
        // Read by the host's configuration at startup
        Environment.SetEnvironmentVariable("Crm__ConnectionString", $"Data Source={Path.Combine(_directory, "crm.db")}");
        _factory = new WebApplicationFactory<Program>();
        Http = _factory.CreateClient();
        return Task.CompletedTask;
    }

    /// <summary>Client HTTP verso il server in memoria, con eventuali gestori intermedi (per simulare ritardi).</summary>
    public HttpClient CreateHttpClient(params DelegatingHandler[] handlers) => _factory.CreateDefaultClient(handlers);

    public async Task<McpClient> ConnectAsync(UserRole role) => await ConnectAsync(role.ToString());

    public async Task<McpClient> ConnectAsync(string roleHeaderValue)
    {
        var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri("http://localhost/mcp"),
                AdditionalHeaders = new Dictionary<string, string> { ["X-Role"] = roleHeaderValue }
            },
            _factory.CreateClient(),
            ownsHttpClient: true);
        return await McpClient.CreateAsync(transport);
    }

    public Task DisposeAsync()
    {
        Http.Dispose();
        _factory.Dispose();
        Environment.SetEnvironmentVariable("Crm__ConnectionString", null);
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_directory, recursive: true); } catch (IOException) { }
        return Task.CompletedTask;
    }
}

[CollectionDefinition(Name)]
public sealed class McpServerCollection : ICollectionFixture<McpServerFixture>
{
    public const string Name = "mcp-server";
}

/// <summary>Collezione separata, con un proprio database, per i test che modificano i dati.</summary>
[CollectionDefinition(Name)]
public sealed class McpServerWritesCollection : ICollectionFixture<McpServerFixture>
{
    public const string Name = "mcp-server-writes";
}
