using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions.Exceptions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

public class PanelSessionTests
{
    private static PanelSession Start() =>
        PanelSession.Start(Guid.NewGuid(), TokenHash.Of("token-1"), Make.Browser, "10.0.0.1", TimeSpan.FromHours(1), Make.Now);

    [Fact]
    public void the_session_works_only_from_its_device()
    {
        var session = Start();

        session.EnsureUsableFrom(Make.Browser, Make.Now.AddMinutes(5));
        var act = () => session.EnsureUsableFrom(Make.OtherBrowser, Make.Now.AddMinutes(5));

        act.Should().Throw<PanelSessionDeviceMismatchException>();
    }

    [Fact]
    public void an_expired_session_is_refused()
    {
        var session = Start();

        var act = () => session.EnsureUsableFrom(Make.Browser, Make.Now.AddHours(1));

        act.Should().Throw<PanelSessionExpiredException>();
    }

    [Fact]
    public void ending_keeps_the_first_reason()
    {
        var session = Start();

        session.End(ESessionEndReason.LoggedOut, Make.Now).Should().BeTrue();
        session.End(ESessionEndReason.RevokedByAdmin, Make.Now).Should().BeFalse();

        session.EndReason.Should().Be(ESessionEndReason.LoggedOut);
        var act = () => session.EnsureUsableFrom(Make.Browser, Make.Now);
        act.Should().Throw<PanelSessionRevokedException>();
    }

    [Fact]
    public void the_token_is_stored_only_as_a_hash()
    {
        TokenHash.Of("token-1").Value.Should().HaveLength(TokenHash.Length).And.NotContain("token-1");
    }
}
