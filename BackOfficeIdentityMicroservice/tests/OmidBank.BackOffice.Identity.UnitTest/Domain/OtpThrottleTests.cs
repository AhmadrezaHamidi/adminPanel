using OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles;
using OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles.Exceptions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

/// <summary>Per-user SMS code limits: wrong codes across challenges lock the user; login SMS per day are capped.</summary>
public class OtpThrottleTests
{
    private static readonly OtpThrottlePolicy Policy = OtpThrottlePolicy.Default;

    [Fact]
    public void the_tenth_wrong_code_within_an_hour_locks_the_user_for_thirty_minutes()
    {
        var throttle = OtpThrottle.Start(Guid.NewGuid(), Make.Now);
        for (var i = 1; i < 10; i++)
            throttle.RecordWrongCode(Policy, Make.Now.AddMinutes(i)).Should().BeFalse();

        throttle.RecordWrongCode(Policy, Make.Now.AddMinutes(10)).Should().BeTrue();

        throttle.IsLocked(Make.Now.AddMinutes(39)).Should().BeTrue();
        throttle.RetryAfterSeconds(Policy, Make.Now.AddMinutes(10)).Should().Be(30 * 60);
        var act = () => throttle.EnsureNotLocked(Make.Now.AddMinutes(39));
        act.Should().Throw<OtpUserLockedException>();
        throttle.IsLocked(Make.Now.AddMinutes(40)).Should().BeFalse();
    }

    [Fact]
    public void wrong_codes_older_than_the_window_are_not_counted()
    {
        var throttle = OtpThrottle.Start(Guid.NewGuid(), Make.Now);
        for (var i = 0; i < 9; i++)
            throttle.RecordWrongCode(Policy, Make.Now);

        throttle.RecordWrongCode(Policy, Make.Now.AddMinutes(60)).Should().BeFalse();
        throttle.WrongCodes.Should().Be(1);
    }

    [Fact]
    public void after_the_lock_the_count_starts_from_zero()
    {
        var throttle = Locked();
        var later = Make.Now.AddMinutes(31);

        throttle.RecordWrongCode(Policy, later).Should().BeFalse();
        throttle.WrongCodes.Should().Be(1);
    }

    [Fact]
    public void the_daily_sms_cap_refuses_the_eleventh_sms_until_the_next_day()
    {
        var throttle = OtpThrottle.Start(Guid.NewGuid(), Make.Now);
        for (var i = 1; i < 10; i++)
            throttle.RecordSms(Policy, Make.Now).Should().BeFalse();
        throttle.RecordSms(Policy, Make.Now).Should().BeTrue("the tenth SMS is the last one of the day");

        var act = () => throttle.RecordSms(Policy, Make.Now.AddHours(1));
        act.Should().Throw<OtpDailySmsLimitException>();
        throttle.RetryAfterSeconds(Policy, Make.Now).Should().Be((int)(Make.Now.Date.AddDays(1) - Make.Now).TotalSeconds);

        throttle.RecordSms(Policy, Make.Now.Date.AddDays(1)).Should().BeFalse();
        throttle.SmsSent.Should().Be(1);
    }

    [Fact]
    public void no_sms_is_sent_while_the_user_is_locked()
    {
        var throttle = Locked();

        var act = () => throttle.RecordSms(Policy, Make.Now.AddMinutes(1));

        act.Should().Throw<OtpUserLockedException>();
        throttle.SmsSent.Should().Be(0);
    }

    [Fact]
    public void a_full_login_clears_wrong_codes_lock_and_sms()
    {
        var throttle = Locked();
        throttle.Reset(Make.Now.AddMinutes(31));
        throttle.RecordSms(Policy, Make.Now.AddMinutes(31));

        throttle.Reset(Make.Now.AddMinutes(32));

        throttle.WrongCodes.Should().Be(0);
        throttle.LockedUntil.Should().BeNull();
        throttle.SmsSent.Should().Be(0);
        throttle.RetryAfterSeconds(Policy, Make.Now.AddMinutes(32)).Should().BeNull();
    }

    [Fact]
    public void zero_turns_a_cap_off()
    {
        var off = new OtpThrottlePolicy(0, TimeSpan.FromHours(1), TimeSpan.FromMinutes(30), 0);
        var throttle = OtpThrottle.Start(Guid.NewGuid(), Make.Now);

        for (var i = 0; i < 50; i++)
        {
            throttle.RecordWrongCode(off, Make.Now).Should().BeFalse();
            throttle.RecordSms(off, Make.Now).Should().BeFalse();
        }

        throttle.IsLocked(Make.Now).Should().BeFalse();
    }

    private static OtpThrottle Locked()
    {
        var throttle = OtpThrottle.Start(Guid.NewGuid(), Make.Now);
        for (var i = 0; i < 10; i++)
            throttle.RecordWrongCode(Policy, Make.Now);
        return throttle;
    }
}
