using Agent.Core.Agent;
using Web.App.Confirmation;

namespace Web.Tests;

public class ConfirmationPresenterTests
{
    private static ConfirmationView Describe(string tool, string json) =>
        ConfirmationPresenter.Describe(new ConfirmationRequest(tool, json, "ignored"));

    [Fact]
    public void KnownTool_GetsItalianTitleEffectAndLabels()
    {
        var view = Describe("schedule_intervention", """{"intervention_id":12,"technician_id":3,"start":"2026-10-26T09:00:00Z"}""");

        Assert.Equal("Pianifica intervento", view.Title);
        Assert.Contains("Pianificato", view.Effect);
        Assert.Equal(
            [("Intervento", "12"), ("Tecnico", "3"), ("Inizio", "26/10/2026 09:00 UTC")],
            view.Fields.Select(f => (f.Label, f.Value)));
    }

    [Fact]
    public void NullArguments_AreLeftOut()
    {
        var view = Describe("reschedule_intervention", """{"intervention_id":5,"new_start":"2026-10-27T10:30:00Z","technician_id":null}""");

        Assert.DoesNotContain(view.Fields, f => f.Label == "Tecnico");
        Assert.Equal(2, view.Fields.Count);
    }

    [Fact]
    public void UnknownToolAndParameter_FallBackToTechnicalNames()
    {
        var view = Describe("delete_everything", """{"force":true}""");

        Assert.Equal("delete_everything", view.Title);
        Assert.Equal(("force", "sì"), (view.Fields[0].Label, view.Fields[0].Value));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    public void ArgumentsThatAreNotAnObject_AreShownAsTheyAre(string json)
    {
        var view = Describe("create_practice", json);

        var field = Assert.Single(view.Fields);
        Assert.Equal(("Parametri", json), (field.Label, field.Value));
    }

    [Fact]
    public void EmptyArguments_GiveNoFields()
    {
        Assert.Empty(Describe("renew_contract", "").Fields);
    }

    [Fact]
    public void FreeText_IsNotMistakenForADate()
    {
        var view = Describe("create_practice", """{"description":"Cliente chiede preventivo T2"}""");

        Assert.Equal("Cliente chiede preventivo T2", view.Fields[0].Value);
    }
}
