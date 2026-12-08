using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>Domain fix 5: one place ends a user's sessions and records it.</summary>
public class PanelSessionRevokerTests
{
    private readonly IPanelSessionsCommandRepository _sessions = Substitute.For<IPanelSessionsCommandRepository>();
    private readonly ISecurityEventLog _securityLog = Substitute.For<ISecurityEventLog>();
    private readonly PanelSessionRevoker _revoker;
    private readonly PanelUser _user = Make.User();

    public PanelSessionRevokerTests() =>
        _revoker = new PanelSessionRevoker(_sessions, new PanelSessionPolicy(), _securityLog);

    private static PanelSession SessionOf(PanelUser user, string token) =>
        PanelSession.Start(user.BusinessId, TokenHash.Of(token), Make.Browser, "10.0.0.1", TimeSpan.FromHours(1), Make.Now);

    private void ActiveSessionsAre(params PanelSession[] sessions) =>
        _sessions.RetrieveActiveAsync(_user.BusinessId, Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(sessions);

    [Fact]
    public async Task every_active_session_ends_with_the_reason()
    {
        var first = SessionOf(_user, "token-1");
        var second = SessionOf(_user, "token-2");
        ActiveSessionsAre(first, second);
        var now = Make.Now.AddMinutes(5);

        var ended = await _revoker.EndAllAsync(_user, ESessionEndReason.PasswordChanged, now, CancellationToken.None);

        ended.Should().Be(2);
        first.EndReason.Should().Be(ESessionEndReason.PasswordChanged);
        second.EndReason.Should().Be(ESessionEndReason.PasswordChanged);
        first.EndedAt.Should().Be(now);
        first.IsActiveAt(now).Should().BeFalse();
    }

    [Fact]
    public async Task the_ended_sessions_are_updated_together_and_logged_once()
    {
        var first = SessionOf(_user, "token-1");
        var second = SessionOf(_user, "token-2");
        ActiveSessionsAre(first, second);

        await _revoker.EndAllAsync(_user, ESessionEndReason.AccessChanged, Make.Now, CancellationToken.None);

        await _sessions.Received(1).UpdateAsync(
            Arg.Is<IReadOnlyCollection<PanelSession>>(updated => updated.Count == 2 && updated.Any(s => ReferenceEquals(s, first)) && updated.Any(s => ReferenceEquals(s, second))),
            Arg.Any<CancellationToken>());
        await _securityLog.Received(1).AddAsync(ESecurityEventType.SessionRevoked, true, _user.BusinessId,
            _user.UserName.Value, "AccessChanged: 2 session(s)", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task no_active_session_means_no_update_and_no_event()
    {
        ActiveSessionsAre();

        var ended = await _revoker.EndAllAsync(_user, ESessionEndReason.UserDeactivated, Make.Now, CancellationToken.None);

        ended.Should().Be(0);
        await _sessions.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
        await _securityLog.DidNotReceiveWithAnyArgs().AddAsync(default, default, default, default, default, default);
    }

    [Fact]
    public async Task a_session_that_already_ended_is_not_counted_again()
    {
        var alreadyEnded = SessionOf(_user, "token-1");
        alreadyEnded.End(ESessionEndReason.LoggedOut, Make.Now);
        var active = SessionOf(_user, "token-2");
        ActiveSessionsAre(alreadyEnded, active);

        var ended = await _revoker.EndAllAsync(_user, ESessionEndReason.RevokedByAdmin, Make.Now.AddMinutes(1), CancellationToken.None);

        ended.Should().Be(1);
        alreadyEnded.EndReason.Should().Be(ESessionEndReason.LoggedOut, "the first reason is kept");
        await _securityLog.Received(1).AddAsync(ESecurityEventType.SessionRevoked, true, _user.BusinessId,
            _user.UserName.Value, "RevokedByAdmin: 1 session(s)", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task it_reads_the_sessions_active_at_the_given_time()
    {
        var now = Make.Now.AddHours(2);
        ActiveSessionsAre();

        await _revoker.EndAllAsync(_user, ESessionEndReason.PasswordReset, now, CancellationToken.None);

        await _sessions.Received(1).RetrieveActiveAsync(_user.BusinessId, now, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task it_does_not_save_the_caller_saves()
    {
        ActiveSessionsAre(SessionOf(_user, "token-1"));

        await _revoker.EndAllAsync(_user, ESessionEndReason.PasswordChanged, Make.Now, CancellationToken.None);

        await _securityLog.DidNotReceiveWithAnyArgs().WriteNowAsync(default, default, default, default, default, default);
    }

    [Fact]
    public async Task a_user_is_required()
    {
        var act = () => _revoker.EndAllAsync(null!, ESessionEndReason.PasswordChanged, Make.Now, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
