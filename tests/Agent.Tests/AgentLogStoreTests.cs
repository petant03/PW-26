using Agent.Core.Agent;
using Agent.Core.Logging;
using Agent.Tests.Support;
using Microsoft.Data.Sqlite;
using static Agent.Core.Llm.FakeLlmProvider;
using Agent.Core.Llm;

namespace Agent.Tests;

public sealed class AgentLogStoreTests : IAsyncLifetime
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "agent-logs-" + Guid.NewGuid().ToString("N") + ".db");
    private AgentLogStore _store = null!;

    public async Task InitializeAsync()
    {
        _store = new AgentLogStore($"Data Source={_path}");
        await _store.EnsureCreatedAsync();
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        try { File.Delete(_path); } catch (IOException) { }
        return Task.CompletedTask;
    }

    private static async Task<AgentRunResult> RunWriteAsync(bool approve)
    {
        var tools = new FakeMcpToolClient().WithTool("write_things", readOnly: false, FakeMcpToolClient.Ok("""{"id":9}"""));
        var llm = new FakeLlmProvider([Calls(Call("c1", "write_things", """{"id":1}""")), Text("Fatto", 50, 7)]);
        var loop = new AgentLoop(llm, tools, new ScriptedConfirmation(approve), new AgentOptions { SystemPrompt = "s" }, TimeProvider.System);
        return await loop.RunAsync([], "crea una cosa");
    }

    [Fact]
    public async Task WriteRun_StoresOneRunRowAndOneRowPerStep_WithTokensAndDuration()
    {
        var result = await RunWriteAsync(approve: true);
        var info = new AgentRunInfo("session-1", "Planner", "fake", "crea una cosa");

        await _store.WriteRunAsync(info, result);
        var rows = await _store.ReadAsync();

        Assert.Equal([LogKinds.Run, LogKinds.Model, LogKinds.Tool, LogKinds.Model], rows.Select(r => r.Kind));
        Assert.All(rows, r => Assert.Equal(info.RunId, r.RunId));
        Assert.All(rows, r => Assert.Equal("Planner", r.Role));
        var run = rows[0];
        Assert.Equal("Completed", run.Outcome);
        Assert.Equal("crea una cosa", run.Content);
        Assert.Equal(result.TotalUsage.PromptTokens, run.PromptTokens);
        var tool = rows[2];
        Assert.Equal("write_things", tool.Name);
        Assert.Equal("""{"id":1}""", tool.Arguments);
        Assert.Equal("Success", tool.Outcome);
        Assert.True(tool.NeededConfirmation);
        Assert.Equal(50, rows[3].PromptTokens);
        Assert.Equal(7, rows[3].CompletionTokens);
    }

    [Fact]
    public async Task DeniedWrite_IsLoggedAsDeniedAndTheRunAsConfirmationDenied()
    {
        var result = await RunWriteAsync(approve: false);

        await _store.WriteRunAsync(new AgentRunInfo("s", "Planner", "fake", "x"), result);
        var rows = await _store.ReadAsync();

        Assert.Equal("ConfirmationDenied", rows[0].Outcome);
        Assert.Equal("Denied", rows.Single(r => r.Kind == LogKinds.Tool).Outcome);
    }

    [Fact]
    public async Task Failure_StoresTheErrorOnTheRunRow()
    {
        var result = new AgentRunResult
        {
            StopReason = StopReason.ModelFailure, Error = "connection refused", NewMessages = [], Steps = [],
            TotalUsage = new TokenUsage(0, 0), StartedAt = DateTimeOffset.UtcNow, Duration = TimeSpan.FromMilliseconds(12)
        };

        await _store.WriteRunAsync(new AgentRunInfo("s", "Administration", "fake", "ciao"), result);

        var row = Assert.Single(await _store.ReadAsync());
        Assert.Equal("ModelFailure", row.Outcome);
        Assert.Equal("connection refused", row.Reasoning);
        Assert.Equal(12, row.DurationMs);
    }

    [Fact]
    public async Task Read_FiltersBySessionAndKeepsTheWriteOrder()
    {
        var result = await RunWriteAsync(approve: true);
        await _store.WriteRunAsync(new AgentRunInfo("a", "Planner", "fake", "1"), result);
        await _store.WriteRunAsync(new AgentRunInfo("b", "Planner", "fake", "2"), result);

        var onlyB = await _store.ReadAsync("b");

        Assert.Equal(4, onlyB.Count);
        Assert.All(onlyB, r => Assert.Equal("b", r.SessionId));
        Assert.Equal(onlyB.Select(r => r.Id).Order(), onlyB.Select(r => r.Id));
    }

    [Fact]
    public async Task Timestamps_AreStoredAndOrderable()
    {
        var result = await RunWriteAsync(approve: true);
        await _store.WriteRunAsync(new AgentRunInfo("s", "Planner", "fake", "x"), result);

        var rows = await _store.ReadAsync();

        Assert.All(rows, r => Assert.True(r.TimestampUtc > DateTimeOffset.UtcNow.AddMinutes(-1)));
    }
}
