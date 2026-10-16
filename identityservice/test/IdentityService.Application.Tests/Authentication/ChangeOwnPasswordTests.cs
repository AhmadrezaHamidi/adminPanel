using IdentityService.Application.Authorization;
using IdentityService.Application.Contracts.Authentication;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.ChangeOwnPassword;
using static IdentityService.Application.Tests.Build;

namespace IdentityService.Application.Tests.Authentication;

public class ChangeOwnPasswordTests
{
    private readonly Mock<IPanelSessionStore> _sessions = new();

    private ChangeOwnPasswordCommandHandler Handler(Mocks m) =>
        new(m.Users.Object, m.Hasher.Object, _sessions.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

    private static ChangeOwnPasswordCommand Command(string current, string next) =>
        new() { CurrentPassword = current, NewPassword = next, ConfirmNewPassword = next, CurrentToken = "tok" };

    [Fact]
    public async Task Wrong_current_password_or_same_password_is_rejected()
    {
        var me = User(1);
        var m = new Mocks().As(ActorFrom(me)).WithUser(me);

        Assert.False((await Handler(m).Handle(Command("bad", "Nn@12345"), default)).IsSuccess);
        Assert.False((await Handler(m).Handle(Command("Old#Pass1", "Old#Pass1"), default)).IsSuccess);
        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Success_keeps_current_session_with_new_version()
    {
        var me = User(1);
        var m = new Mocks().As(ActorFrom(me)).WithUser(me);
        var version = me.PermissionVersion;

        var result = await Handler(m).Handle(Command("Old#Pass1", "Nn@12345"), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("H:Nn@12345", me.PasswordHash);
        _sessions.Verify(s => s.Save("tok", 1, version + 1), Times.Once);
        m.VerifySaved();
    }
}
