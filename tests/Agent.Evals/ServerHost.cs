using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace Agent.Evals;

/// <summary>
/// Un server MCP vero, avviato come processo figlio con un database nuovo (stessi dati sintetici, stessa data simulata).
/// Un server per scenario: le scritture di uno scenario non sporcano il successivo.
/// </summary>
public sealed class ServerHost : IAsyncDisposable
{
    private readonly Process _process;

    private ServerHost(Process process, Uri endpoint)
    {
        _process = process;
        Endpoint = endpoint;
    }

    public Uri Endpoint { get; }

    public static async Task<ServerHost> StartAsync(string serverDll, string databasePath, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var port = FreePort();
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Path.GetDirectoryName(serverDll)!,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var argument in new[]
                 {
                     serverDll, "--environment", "Development", "--urls", $"http://127.0.0.1:{port}",
                     $"--Crm:ConnectionString=Data Source={databasePath}", $"--Crm:SimulatedNow={now:O}", "--Crm:SeedOnStartup=true"
                 })
            info.ArgumentList.Add(argument);

        var process = Process.Start(info) ?? throw new InvalidOperationException("Could not start the MCP server process.");
        // Nobody reads the output: drain it so the pipe never fills and blocks the server
        process.OutputDataReceived += (_, _) => { };
        process.ErrorDataReceived += (_, _) => { };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        var host = new ServerHost(process, new Uri($"http://127.0.0.1:{port}/mcp"));
        try
        {
            await host.WaitUntilHealthyAsync(new Uri($"http://127.0.0.1:{port}/health"), cancellationToken);
            return host;
        }
        catch
        {
            await host.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync()
    {
        try
        {
            if (!_process.HasExited) _process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // Already gone
        }
        _process.Dispose();
        return ValueTask.CompletedTask;
    }

    private async Task WaitUntilHealthyAsync(Uri health, CancellationToken cancellationToken)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            if (_process.HasExited) throw new InvalidOperationException($"The MCP server exited at startup (code {_process.ExitCode}).");
            try
            {
                if ((await http.GetAsync(health, cancellationToken)).IsSuccessStatusCode) return;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                // Not listening yet
            }
            await Task.Delay(250, cancellationToken);
        }
        throw new TimeoutException("The MCP server did not become healthy within 60 seconds.");
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
