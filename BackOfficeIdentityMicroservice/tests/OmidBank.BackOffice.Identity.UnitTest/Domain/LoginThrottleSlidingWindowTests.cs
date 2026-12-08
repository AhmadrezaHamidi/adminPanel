using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles;
using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles.Exceptions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

/// <summary>
/// Domain fix 8: the window slides from the last wrong password (after its wait), so slow guessing keeps counting,
/// and from <see cref="LoginThrottle.LongLockThreshold"/> wrong passwords the name is locked for <see cref="LoginThrottle.LongLock"/>.
/// </summary>
public class LoginThrottleSlidingWindowTests
{
    private static readonly TimeSpan Slow = TimeSpan.FromMinutes(15);

    private static LoginThrottle FailedTimes(int count, out DateTime last)
    {
        var throttle = LoginThrottle.Start("m.karimi", Make.Now);
        last = Make.Now;
        for (var i = 0; i < count; i++)
        {
            last = Make.Now + Slow * i;
            throttle.EnsureAllowed(last);
            throttle.RecordFailure(last);
        }

        return throttle;
    }

    [Fact]
    public void one_wrong_password_every_fifteen_minutes_keeps_counting()
    {
        var throttle = FailedTimes(LoginThrottle.LockThreshold, out _);

        throttle.FailedCount.Should().Be(LoginThrottle.LockThreshold,
            "15 minutes between tries is shorter than the 20 minute quiet window, so nothing is forgotten");
    }

    [Fact]
    public void slow_guessing_reaches_the_long_lock()
    {
        var throttle = FailedTimes(LoginThrottle.LongLockThreshold, out var last);

        throttle.FailedCount.Should().Be(LoginThrottle.LongLockThreshold);
        var act = () => throttle.EnsureAllowed(last.AddMinutes(29));
        act.Should().Throw<LoginThrottledException>();
    }

    [Fact]
    public void the_long_lock_lasts_thirty_minutes()
    {
        var throttle = FailedTimes(LoginThrottle.LongLockThreshold, out var last);

        var tooSoon = () => throttle.EnsureAllowed(last + LoginThrottle.LongLock - TimeSpan.FromSeconds(1));
        tooSoon.Should().Throw<LoginThrottledException>();

        throttle.EnsureAllowed(last + LoginThrottle.LongLock);
    }

    [Fact]
    public void every_wrong_password_after_twenty_locks_again()
    {
        var throttle = FailedTimes(LoginThrottle.LongLockThreshold, out var last);
        var next = last + LoginThrottle.LongLock;

        throttle.RecordFailure(next).Should().BeFalse("only reaching 5 and 20 is logged as UserLocked");

        throttle.FailedCount.Should().Be(LoginThrottle.LongLockThreshold + 1);
        var act = () => throttle.EnsureAllowed(next.AddMinutes(10));
        act.Should().Throw<LoginThrottledException>();
    }

    [Fact]
    public void reaching_five_and_reaching_twenty_are_reported_as_locks()
    {
        var throttle = LoginThrottle.Start("m.karimi", Make.Now);
        var locks = new List<int>();

        for (var count = 1; count <= LoginThrottle.LongLockThreshold + 3; count++)
            if (throttle.RecordFailure(Make.Now))
                locks.Add(count);

        locks.Should().Equal(LoginThrottle.LockThreshold, LoginThrottle.LongLockThreshold);
    }

    [Fact]
    public void the_count_clears_only_after_the_lock_and_the_quiet_window()
    {
        var throttle = FailedTimes(LoginThrottle.LongLockThreshold, out var last);
        var stillCounted = last + LoginThrottle.LongLock + LoginThrottle.Window - TimeSpan.FromMinutes(1);

        throttle.RecordFailure(stillCounted);

        throttle.FailedCount.Should().Be(LoginThrottle.LongLockThreshold + 1);
    }

    [Fact]
    public void after_the_lock_and_the_quiet_window_the_name_starts_from_zero()
    {
        var throttle = FailedTimes(LoginThrottle.LongLockThreshold, out var last);
        var forgotten = last + LoginThrottle.LongLock + LoginThrottle.Window;

        throttle.EnsureAllowed(forgotten);
        throttle.RecordFailure(forgotten).Should().BeFalse();

        throttle.FailedCount.Should().Be(1);
    }

    [Fact]
    public void below_five_twenty_quiet_minutes_clear_the_count()
    {
        var throttle = LoginThrottle.Start("m.karimi", Make.Now);
        for (var i = 0; i < LoginThrottle.LockThreshold - 1; i++)
            throttle.RecordFailure(Make.Now);

        throttle.RecordFailure(Make.Now + LoginThrottle.Window);

        throttle.FailedCount.Should().Be(1);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 0)]
    [InlineData(5, 10)]
    [InlineData(10, 60)]
    [InlineData(15, 120)]
    [InlineData(19, 120)]
    [InlineData(20, 1800)]
    [InlineData(100, 1800)]
    public void the_delay_grows_with_the_count(int failed, int seconds) =>
        LoginThrottle.DelayAfter(failed).Should().Be(TimeSpan.FromSeconds(seconds));

    [Fact]
    public void the_right_password_still_clears_a_long_lock_count()
    {
        var throttle = FailedTimes(LoginThrottle.LongLockThreshold, out var last);
        var later = last + LoginThrottle.LongLock;

        throttle.Reset(later);

        throttle.FailedCount.Should().Be(0);
        throttle.EnsureAllowed(later);
    }
}
