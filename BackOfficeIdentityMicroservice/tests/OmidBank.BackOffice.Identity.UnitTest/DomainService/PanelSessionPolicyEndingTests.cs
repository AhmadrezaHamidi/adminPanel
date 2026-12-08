using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.DomainService;

/// <summary>Domain fix 12: sessions are ended in a plain loop; the behaviour stays the same.</summary>
public class PanelSessionPolicyEndingTests
{
    private readonly PanelSessionPolicy _policy = new();

    private static PanelSession SessionOf(Guid userId, string token, DateTime startedAt) =>
        PanelSession.Start(userId, TokenHash.Of(token), Make.Browser, null, TimeSpan.FromHours(1), startedAt);

    [Fact]
    public void end_all_walks_a_lazy_sequence_once()
    {
        var userId = Guid.NewGuid();
        var created = 0;
        IEnumerable<PanelSession> Lazy()
        {
            for (var i = 0; i < 3; i++)
            {
                created++;
                yield return SessionOf(userId, $"t{i}", Make.Now);
            }
        }

        var ended = _policy.EndAll(Lazy(), ESessionEndReason.PasswordChanged, Make.Now.AddMinutes(1));

        ended.Should().HaveCount(3);
        created.Should().Be(3, "each session is made, and ended, exactly once");
        ended.Should().OnlyContain(session => session.EndReason == ESessionEndReason.PasswordChanged);
    }

    [Fact]
    public void end_all_of_nothing_is_empty()
    {
        _policy.EndAll([], ESessionEndReason.UserDeactivated, Make.Now).Should().BeEmpty();
    }

    [Fact]
    public void end_all_needs_a_sequence()
    {
        var act = () => _policy.EndAll(null!, ESessionEndReason.UserDeactivated, Make.Now);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void with_three_sessions_allowed_the_two_newest_stay()
    {
        var user = Make.User();
        var s1 = SessionOf(user.BusinessId, "1", Make.Now);
        var s2 = SessionOf(user.BusinessId, "2", Make.Now.AddMinutes(1));
        var s3 = SessionOf(user.BusinessId, "3", Make.Now.AddMinutes(2));
        var s4 = SessionOf(user.BusinessId, "4", Make.Now.AddMinutes(3));
        var now = Make.Now.AddMinutes(5);

        var opening = _policy.Open(user, [s3, s1, s4, s2], TokenHash.Of("new"), Make.Browser, null,
            TimeSpan.FromHours(1), 3, now);

        opening.Ended.Select(session => session.TokenHash).Should().BeEquivalentTo(new[] { s1.TokenHash, s2.TokenHash });
        s3.IsActiveAt(now).Should().BeTrue();
        s4.IsActiveAt(now).Should().BeTrue();
    }

    [Fact]
    public void open_leaves_other_users_and_expired_sessions_alone()
    {
        var user = Make.User();
        var someoneElse = SessionOf(Guid.NewGuid(), "other", Make.Now);
        var expired = SessionOf(user.BusinessId, "expired", Make.Now.AddHours(-2));
        var now = Make.Now.AddMinutes(1);

        var opening = _policy.Open(user, [someoneElse, expired], TokenHash.Of("new"), Make.Browser, null,
            TimeSpan.FromHours(1), 1, now);

        opening.Ended.Should().BeEmpty();
        someoneElse.EndReason.Should().BeNull();
        expired.EndReason.Should().BeNull();
    }

    [Fact]
    public void an_already_ended_session_is_not_reported_by_open()
    {
        var user = Make.User();
        var loggedOut = SessionOf(user.BusinessId, "a", Make.Now);
        loggedOut.End(ESessionEndReason.LoggedOut, Make.Now);

        var opening = _policy.Open(user, [loggedOut], TokenHash.Of("new"), Make.Browser, null,
            TimeSpan.FromHours(1), 1, Make.Now.AddMinutes(1));

        opening.Ended.Should().BeEmpty();
        loggedOut.EndReason.Should().Be(ESessionEndReason.LoggedOut);
    }

    [Fact]
    public void at_least_one_session_must_be_allowed()
    {
        var act = () => _policy.Open(Make.User(), [], TokenHash.Of("new"), Make.Browser, null, TimeSpan.FromHours(1), 0, Make.Now);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
