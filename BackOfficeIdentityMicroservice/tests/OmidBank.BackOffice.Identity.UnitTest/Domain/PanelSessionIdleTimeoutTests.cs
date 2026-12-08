using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions.Exceptions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

/// <summary>Idle timeout: a session with no request for the configured time ends; activity keeps it alive.</summary>
public class PanelSessionIdleTimeoutTests
{
    private static readonly TimeSpan Idle = TimeSpan.FromMinutes(15);

    private static PanelSession Start() =>
        PanelSession.Start(Guid.NewGuid(), TokenHash.Of("token-1"), Make.Browser, "10.0.0.1", TimeSpan.FromHours(24), Make.Now);

    [Fact]
    public void a_new_session_was_last_seen_when_it_started()
    {
        Start().LastSeenAt.Should().Be(Make.Now);
    }

    [Fact]
    public void a_session_used_within_the_idle_time_stays_open()
    {
        var session = Start();

        session.EndIfIdle(Idle, Make.Now.AddMinutes(14).AddSeconds(59)).Should().BeFalse();

        session.IsActiveAt(Make.Now.AddMinutes(15)).Should().BeTrue();
    }

    [Fact]
    public void an_idle_session_ends_with_the_idle_reason_and_is_refused()
    {
        var session = Start();
        var now = Make.Now.Add(Idle);

        session.EndIfIdle(Idle, now).Should().BeTrue();

        session.EndReason.Should().Be(ESessionEndReason.IdleTimeout);
        session.EndedAt.Should().Be(now);
        session.DomainEvents.OfType<PanelSessionEnded>().Should().ContainSingle()
            .Which.Reason.Should().Be(ESessionEndReason.IdleTimeout);
        var act = () => session.EnsureUsableFrom(Make.Browser, now);
        act.Should().Throw<PanelSessionRevokedException>();
    }

    [Fact]
    public void activity_moves_the_idle_window_forward()
    {
        var session = Start();

        session.Touch(Idle, Make.Now.AddMinutes(10)).Should().BeTrue();

        session.LastSeenAt.Should().Be(Make.Now.AddMinutes(10));
        session.EndIfIdle(Idle, Make.Now.AddMinutes(24)).Should().BeFalse();
        session.EndIfIdle(Idle, Make.Now.AddMinutes(25)).Should().BeTrue();
    }

    [Fact]
    public void touch_writes_at_most_once_per_interval()
    {
        var session = Start();

        session.Touch(Idle, Make.Now.AddSeconds(30)).Should().BeFalse();
        session.LastSeenAt.Should().Be(Make.Now);

        session.Touch(Idle, Make.Now.Add(PanelSession.TouchInterval)).Should().BeTrue();
        session.Touch(Idle, Make.Now.Add(PanelSession.TouchInterval).AddSeconds(10)).Should().BeFalse();
    }

    [Fact]
    public void an_ended_session_is_not_touched_and_keeps_its_first_reason()
    {
        var session = Start();
        session.End(ESessionEndReason.LoggedOut, Make.Now);

        session.Touch(Idle, Make.Now.AddMinutes(5)).Should().BeFalse();
        session.EndIfIdle(Idle, Make.Now.AddHours(1)).Should().BeFalse();

        session.EndReason.Should().Be(ESessionEndReason.LoggedOut);
    }

    [Fact]
    public void a_short_idle_timeout_is_touched_often_enough_to_keep_an_active_user()
    {
        var session = Start();
        var oneMinute = TimeSpan.FromMinutes(1);

        session.Touch(oneMinute, Make.Now.AddSeconds(30)).Should().BeTrue();

        session.EndIfIdle(oneMinute, Make.Now.AddSeconds(60)).Should().BeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void zero_or_negative_idle_timeout_is_off(int minutes)
    {
        var session = Start();

        session.EndIfIdle(TimeSpan.FromMinutes(minutes), Make.Now.AddHours(23)).Should().BeFalse();
    }
}
