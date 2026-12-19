using Agent.Core.Logging;
using Web.App.ViewModels;

namespace Web.Tests;

public class LogRunTests
{
    private static Log Row(int id, string runId, string kind, bool confirmed = false) =>
        new() { Id = id, RunId = runId, Kind = kind, NeededConfirmation = confirmed };

    [Fact]
    public void Rows_AreGroupedByRun_NewestFirst_StepsInOrder()
    {
        var rows = new[]
        {
            Row(1, "a", LogKinds.Run), Row(2, "a", LogKinds.Model), Row(3, "a", LogKinds.Tool),
            Row(4, "b", LogKinds.Run), Row(5, "b", LogKinds.Model)
        };

        var runs = LogRun.Group(rows);

        Assert.Equal(["b", "a"], runs.Select(r => r.Run.RunId));
        Assert.Equal([2, 3], runs[1].Steps.Select(s => s.Id));
        Assert.Equal(1, runs[1].ToolCalls);
        Assert.Equal(0, runs[0].ToolCalls);
    }

    [Fact]
    public void RunWithoutItsRunRow_IsSkipped()
    {
        Assert.Empty(LogRun.Group([Row(2, "orphan", LogKinds.Tool)]));
    }

    [Fact]
    public void ConfirmationIsReportedWhenAnyStepNeededIt()
    {
        var run = Assert.Single(LogRun.Group([Row(1, "a", LogKinds.Run), Row(2, "a", LogKinds.Tool, confirmed: true)]));

        Assert.True(run.NeededConfirmation);
    }
}
