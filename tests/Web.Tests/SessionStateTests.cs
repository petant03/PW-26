using Crm.Shared;
using Web.App.Roles;
using Web.App.State;

namespace Web.Tests;

public class SessionStateTests
{
    [Fact]
    public void ChangingRole_NotifiesAndOpensANewSession()
    {
        var session = new SessionState();
        var before = session.SessionId;
        var notified = 0;
        session.Changed += () => notified++;

        session.SetRole(UserRole.Administration);

        Assert.Equal(UserRole.Administration, session.Role);
        Assert.NotEqual(before, session.SessionId);
        Assert.Equal(1, notified);
    }

    [Fact]
    public void SelectingTheSameRoleAgain_ChangesNothing()
    {
        var session = new SessionState();
        var before = session.SessionId;
        var notified = 0;
        session.Changed += () => notified++;

        session.SetRole(session.Role);

        Assert.Equal(before, session.SessionId);
        Assert.Equal(0, notified);
    }

    [Fact]
    public void EveryRoleHasAProfileWithExamples()
    {
        Assert.Equal(Enum.GetValues<UserRole>().Length, RoleProfile.All.Count);
        Assert.All(RoleProfile.All, p =>
        {
            Assert.False(string.IsNullOrWhiteSpace(p.DisplayName));
            Assert.False(string.IsNullOrWhiteSpace(p.PromptDescription));
            Assert.NotEmpty(p.Examples);
        });
    }
}
