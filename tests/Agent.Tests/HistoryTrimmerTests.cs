using Agent.Core.Agent;
using Agent.Core.Llm;

namespace Agent.Tests;

public class HistoryTrimmerTests
{
    private static readonly ToolCallRequest Call = new("c1", "list_interventions", "{}");

    /// <summary>Uno scambio completo: domanda, chiamata di tool, risultato, risposta.</summary>
    private static List<ChatMessage> Turn(string question, int resultChars = 1000) =>
    [
        ChatMessage.User(question),
        ChatMessage.Assistant("", [Call]),
        ChatMessage.ToolResult(Call, new string('x', resultChars)),
        ChatMessage.Assistant("risposta a " + question)
    ];

    private static List<ChatMessage> Turns(int count) => Enumerable.Range(1, count).SelectMany(i => Turn($"domanda {i}")).ToList();

    [Fact]
    public void EmptyHistory_StaysEmpty() => Assert.Empty(HistoryTrimmer.Trim([], 6, 6000));

    [Fact]
    public void ShortHistory_IsOnlyLightenedNotCut()
    {
        var result = HistoryTrimmer.Trim(Turns(2), maxTurns: 6, maxEstimatedTokens: 100_000);

        Assert.Equal(8, result.Count);
    }

    [Fact]
    public void OnlyTheLastTurnsAreKept_AndTheCutIsAtATurnBoundary()
    {
        var result = HistoryTrimmer.Trim(Turns(5), maxTurns: 2, maxEstimatedTokens: 100_000);

        Assert.Equal(ChatRole.User, result[0].Role);
        Assert.Equal("domanda 4", result[0].Content);
        Assert.Equal(8, result.Count);
    }

    [Fact]
    public void BulkyToolResultsOfOlderTurnsAreEmptied_ButTheLastTurnStaysWhole()
    {
        var result = HistoryTrimmer.Trim(Turns(3), maxTurns: 6, maxEstimatedTokens: 100_000);

        var toolResults = result.Where(m => m.Role == ChatRole.Tool).ToList();
        Assert.Equal([HistoryTrimmer.OmittedToolResult, HistoryTrimmer.OmittedToolResult], toolResults.Take(2).Select(m => m.Content));
        Assert.Equal(1000, toolResults[2].Content.Length);
    }

    [Fact]
    public void SmallToolResultsAreKeptEvenInOlderTurns()
    {
        var history = Turn("a", resultChars: 50).Concat(Turn("b")).ToList();

        var result = HistoryTrimmer.Trim(history, 6, 100_000);

        Assert.Equal(50, result.First(m => m.Role == ChatRole.Tool).Content.Length);
    }

    [Fact]
    public void TheToolCallAndItsResultStayPaired()
    {
        var result = HistoryTrimmer.Trim(Turns(4), maxTurns: 3, maxEstimatedTokens: 100_000);

        var callIds = result.SelectMany(m => m.ToolCalls).Select(c => c.Id).Order();
        var resultIds = result.Where(m => m.Role == ChatRole.Tool).Select(m => m.ToolCallId!).Order();
        Assert.Equal(callIds, resultIds);
    }

    [Fact]
    public void OverTheTokenBudget_OldestTurnsGoFirstButOneAlwaysRemains()
    {
        var history = Turns(4);

        var tight = HistoryTrimmer.Trim(history, maxTurns: 6, maxEstimatedTokens: 1);

        Assert.Equal("domanda 4", tight[0].Content);
        Assert.Equal(4, tight.Count);
    }

    [Fact]
    public void TokenEstimate_GrowsWithTheContent()
    {
        var small = HistoryTrimmer.EstimateTokens([ChatMessage.User("ciao")]);
        var large = HistoryTrimmer.EstimateTokens([ChatMessage.User(new string('a', 3000))]);

        Assert.True(large > small + 900);
    }
}
