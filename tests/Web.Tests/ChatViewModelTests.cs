using Agent.Core.Agent;
using Agent.Core.Llm;
using Agent.Core.Mcp;
using Crm.Shared;
using Web.App.State;
using Web.App.ViewModels;
using Web.Tests.Support;
using static Web.Tests.Support.FakeAgentRunner;

namespace Web.Tests;

public class ChatViewModelTests
{
    private static (ChatViewModel Vm, SessionState Session) Create(FakeAgentRunner runner)
    {
        var session = new SessionState();
        return (new ChatViewModel(session, runner), session);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++) await Task.Delay(10);
        Assert.True(condition(), "condition not reached in time");
    }

    [Fact]
    public async Task Send_ShowsTheQuestionAndTheAnswerWithUsage()
    {
        var (vm, _) = Create(Answering("Ciao"));

        await vm.SendAsync("  salve  ");

        Assert.Equal([ChatEntryKind.User, ChatEntryKind.Assistant], vm.Entries.Select(e => e.Kind));
        Assert.Equal("salve", vm.Entries[0].Text);
        Assert.Equal(new TokenUsage(100, 20), vm.Entries[1].Usage);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task EmptyMessage_IsIgnored()
    {
        var runner = Answering("x");
        var (vm, _) = Create(runner);

        await vm.SendAsync("   ");

        Assert.Empty(vm.Entries);
        Assert.Empty(runner.Requests);
    }

    [Fact]
    public async Task TheRequestCarriesTheRoleTheSessionAndTheHistoryOfPreviousTurns()
    {
        var runner = Answering("risposta");
        var (vm, session) = Create(runner);
        session.SetRole(UserRole.Administration);

        await vm.SendAsync("uno");
        await vm.SendAsync("due");

        Assert.All(runner.Requests, r => Assert.Equal(UserRole.Administration, r.Role));
        Assert.Equal(session.SessionId, runner.Requests[1].SessionId);
        Assert.Empty(runner.Requests[0].History);
        Assert.Equal(2, runner.Requests[1].History.Count);
        Assert.Equal("due", runner.Requests[1].UserMessage);
    }

    [Fact]
    public async Task ToolStepsAppearWhileTheRequestIsStillRunning()
    {
        var release = new TaskCompletionSource();
        var runner = new FakeAgentRunner(async (_, _, progress, _) =>
        {
            progress.Report(WriteStep());
            await release.Task;
            return Result(StopReason.Completed, "fatto");
        });
        var (vm, _) = Create(runner);

        var sending = vm.SendAsync("programma");
        await WaitUntilAsync(() => vm.Entries.Any(e => e.Kind == ChatEntryKind.Tool));

        Assert.True(vm.IsBusy);
        Assert.Equal("schedule_intervention", vm.Entries.Last().Tool!.ToolName);
        release.SetResult();
        await sending;
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task While_Busy_AnotherMessageIsIgnored()
    {
        var release = new TaskCompletionSource();
        var runner = new FakeAgentRunner(async (_, _, _, _) =>
        {
            await release.Task;
            return Result(StopReason.Completed, "ok");
        });
        var (vm, _) = Create(runner);

        var first = vm.SendAsync("uno");
        await vm.SendAsync("due");
        release.SetResult();
        await first;

        Assert.Single(runner.Requests);
        Assert.Single(vm.Entries, e => e.Kind == ChatEntryKind.User);
    }

    [Theory]
    [InlineData(true, ToolOutcome.Success)]
    [InlineData(false, ToolOutcome.Denied)]
    public async Task Confirmation_WaitsForTheUserAndReturnsTheirDecision(bool approve, ToolOutcome expectedOutcome)
    {
        ConfirmationDecision? decision = null;
        var runner = new FakeAgentRunner(async (_, confirmation, progress, ct) =>
        {
            decision = await confirmation.ConfirmAsync(new ConfirmationRequest("schedule_intervention", "{}", "WRITE."), ct);
            progress.Report(WriteStep(decision.Approved ? ToolOutcome.Success : ToolOutcome.Denied));
            return Result(StopReason.Completed, "ok");
        });
        var (vm, _) = Create(runner);

        var sending = vm.SendAsync("programma");
        await WaitUntilAsync(() => vm.PendingConfirmation is not null);
        Assert.Equal("schedule_intervention", vm.PendingConfirmation!.ToolName);
        Assert.Contains("conferma", vm.Status);
        if (approve) vm.Approve(); else vm.Deny();
        await sending;

        Assert.Equal(approve, decision!.Approved);
        Assert.Null(vm.PendingConfirmation);
        Assert.Equal(expectedOutcome, vm.Entries.Single(e => e.Kind == ChatEntryKind.Tool).Tool!.Outcome);
    }

    [Fact]
    public async Task Cancel_WhileWaitingForConfirmation_StopsTheRequestWithANotice()
    {
        var runner = new FakeAgentRunner(async (_, confirmation, _, ct) =>
        {
            await confirmation.ConfirmAsync(new ConfirmationRequest("t", "{}", "d"), ct);
            return Result(StopReason.Completed, "non deve arrivare");
        });
        var (vm, _) = Create(runner);

        var sending = vm.SendAsync("programma");
        await WaitUntilAsync(() => vm.PendingConfirmation is not null);
        vm.Cancel();
        await sending;

        Assert.Equal("Richiesta interrotta.", vm.Entries.Last().Text);
        Assert.Equal(ChatEntryKind.Notice, vm.Entries.Last().Kind);
        Assert.Null(vm.PendingConfirmation);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task ModelFailure_ShowsAnError()
    {
        var (vm, _) = Create(new FakeAgentRunner((_, _, _, _) => Task.FromResult(Result(StopReason.ModelFailure, "", "connection refused"))));

        await vm.SendAsync("ciao");

        Assert.Equal(ChatEntryKind.Error, vm.Entries.Last().Kind);
        Assert.Contains("connection refused", vm.Entries.Last().Text);
    }

    [Fact]
    public async Task IterationLimit_ExplainsWhatHappened()
    {
        var (vm, _) = Create(new FakeAgentRunner((_, _, _, _) => Task.FromResult(Result(StopReason.IterationLimit, ""))));

        await vm.SendAsync("ciao");

        Assert.Equal(ChatEntryKind.Notice, vm.Entries.Last().Kind);
        Assert.Contains("troppi passaggi", vm.Entries.Last().Text);
    }

    [Fact]
    public async Task ServerUnreachable_ShowsAnErrorInsteadOfCrashing()
    {
        var (vm, _) = Create(new FakeAgentRunner((_, _, _, _) => throw new HttpRequestException("refused")));

        await vm.SendAsync("ciao");

        Assert.Equal(ChatEntryKind.Error, vm.Entries.Last().Kind);
        Assert.Contains("refused", vm.Entries.Last().Text);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task ChangingRole_ClearsTheConversationAndTheModelHistory()
    {
        var runner = Answering("ok");
        var (vm, session) = Create(runner);
        await vm.SendAsync("uno");

        session.SetRole(UserRole.Administration);
        await vm.SendAsync("due");

        Assert.Equal(2, vm.Entries.Count);
        Assert.Empty(runner.Requests[1].History);
    }

    [Fact]
    public async Task ChangingRole_WhileBusy_DiscardsTheLateAnswer()
    {
        var release = new TaskCompletionSource();
        var runner = new FakeAgentRunner(async (_, _, _, ct) =>
        {
            await release.Task;
            return Result(StopReason.Completed, "risposta in ritardo");
        });
        var (vm, session) = Create(runner);

        var sending = vm.SendAsync("uno");
        session.SetRole(UserRole.Administration);
        release.SetResult();
        await sending;

        Assert.Empty(vm.Entries);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Clear_StartsANewSession()
    {
        var (vm, session) = Create(Answering("ok"));
        var before = session.SessionId;
        await vm.SendAsync("uno");

        vm.Clear();

        Assert.Empty(vm.Entries);
        Assert.NotEqual(before, session.SessionId);
    }

    [Fact]
    public async Task Changed_IsRaisedForEveryVisibleChange()
    {
        var (vm, _) = Create(Answering("ok"));
        var raised = 0;
        vm.Changed += () => raised++;

        await vm.SendAsync("uno");

        Assert.True(raised >= 2);
    }
}
