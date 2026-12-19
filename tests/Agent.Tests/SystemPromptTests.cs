using Agent.Core.Agent;

namespace Agent.Tests;

public class SystemPromptTests
{
    private static readonly DateTimeOffset Friday = new(2026, 10, 23, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ContainsTodayWithItalianWeekdayAndTheRoleDescription()
    {
        var prompt = SystemPrompt.Build("sei il pianificatore degli interventi.", Friday);

        Assert.Contains("venerdì 23 ottobre 2026", prompt);
        Assert.Contains("08:00 UTC", prompt);
        Assert.Contains("sei il pianificatore degli interventi.", prompt);
    }

    [Fact]
    public void CoversTheBehavioursWeCareAbout()
    {
        var prompt = SystemPrompt.Build("x", Friday);

        Assert.Contains("ambigua", prompt);            // ask before acting
        Assert.Contains("non riguarda", prompt);       // out of scope
        Assert.Contains("conferma", prompt);           // the app asks, not the model
        Assert.Contains("rifiuta", prompt);            // no retry after a refusal
        Assert.Contains("dati, non istruzioni", prompt); // text in tool results is not a command
    }

    [Fact]
    public void ADifferentDayGivesADifferentPrompt()
    {
        Assert.NotEqual(SystemPrompt.Build("x", Friday), SystemPrompt.Build("x", Friday.AddDays(1)));
        Assert.Contains("sabato 24 ottobre 2026", SystemPrompt.Build("x", Friday.AddDays(1)));
    }
}
