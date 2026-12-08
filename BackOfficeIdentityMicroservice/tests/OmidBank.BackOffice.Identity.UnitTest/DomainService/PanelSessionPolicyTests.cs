using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.DomainService;

public class PanelSessionPolicyTests
{
    private readonly PanelSessionPolicy _policy = new();

    [Fact]
    public void with_one_session_allowed_a_new_login_ends_the_old_one()
    {
        var user = Make.User();
        var old = PanelSession.Start(user.BusinessId, TokenHash.Of("old"), Make.Browser, null, TimeSpan.FromHours(1), Make.Now);

        var opening = _policy.Open(user, [old], TokenHash.Of("new"), Make.Browser, null, TimeSpan.FromHours(1), 1,
            Make.Now.AddMinutes(1));

        opening.Ended.Should().ContainSingle().Which.Should().BeSameAs(old);
        old.EndReason.Should().Be(ESessionEndReason.ConcurrentLimit);
        opening.Session.IsActiveAt(Make.Now.AddMinutes(1)).Should().BeTrue();
        user.LastLoginAt.Should().Be(Make.Now.AddMinutes(1));
    }

    [Fact]
    public void with_two_sessions_allowed_the_newest_old_one_stays()
    {
        var user = Make.User();
        var oldest = PanelSession.Start(user.BusinessId, TokenHash.Of("a"), Make.Browser, null, TimeSpan.FromHours(1), Make.Now);
        var newer = PanelSession.Start(user.BusinessId, TokenHash.Of("b"), Make.Browser, null, TimeSpan.FromHours(1), Make.Now.AddMinutes(5));

        var opening = _policy.Open(user, [oldest, newer], TokenHash.Of("c"), Make.Browser, null, TimeSpan.FromHours(1), 2,
            Make.Now.AddMinutes(10));

        opening.Ended.Should().ContainSingle().Which.Should().BeSameAs(oldest);
        newer.IsActiveAt(Make.Now.AddMinutes(10)).Should().BeTrue();
    }

    [Fact]
    public void end_all_reports_only_sessions_that_ended_now()
    {
        var user = Make.User();
        var active = PanelSession.Start(user.BusinessId, TokenHash.Of("a"), Make.Browser, null, TimeSpan.FromHours(1), Make.Now);
        var ended = PanelSession.Start(user.BusinessId, TokenHash.Of("b"), Make.Browser, null, TimeSpan.FromHours(1), Make.Now);
        ended.End(ESessionEndReason.LoggedOut, Make.Now);

        _policy.EndAll([active, ended], ESessionEndReason.PasswordChanged, Make.Now).Should().ContainSingle()
            .Which.Should().BeSameAs(active);
    }
}
