using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Login;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>Edge cases of the in-memory password spraying guard (same rule as the Redis one).</summary>
public class LoginSprayGuardEdgeTests
{
    private static InMemoryLoginSprayGuard NewGuard(FixedTimeProvider time, int max = 10) =>
        new(Options.Create(new LoginOptions { SprayMaxUserNames = max }), time);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task a_missing_ip_is_never_counted_or_locked(string? ip)
    {
        var guard = NewGuard(new FixedTimeProvider(Make.Now));
        for (var i = 0; i < 30; i++)
            await guard.RecordFailureAsync(ip, $"user-{i}", CancellationToken.None);

        (await guard.IsLockedAsync(ip, CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public async Task below_the_limit_does_not_lock_and_the_tenth_name_does()
    {
        var guard = NewGuard(new FixedTimeProvider(Make.Now));
        for (var i = 0; i < 9; i++)
            await guard.RecordFailureAsync("10.7.7.7", $"user-{i}", CancellationToken.None);

        (await guard.IsLockedAsync("10.7.7.7", CancellationToken.None)).Should().BeFalse();

        await guard.RecordFailureAsync("10.7.7.7", "user-9", CancellationToken.None);
        (await guard.IsLockedAsync("10.7.7.7", CancellationToken.None)).Should().BeTrue();
    }

    [Fact]
    public async Task every_new_failure_restarts_the_window()
    {
        var time = new FixedTimeProvider(Make.Now);
        var guard = NewGuard(time);
        for (var i = 0; i < 9; i++)
            await guard.RecordFailureAsync("10.8.8.8", $"user-{i}", CancellationToken.None);

        time.Now = Make.Now.AddMinutes(10);
        await guard.RecordFailureAsync("10.8.8.8", "user-9", CancellationToken.None);

        // 20 minutes after the first failure but only 10 after the last: still locked.
        time.Now = Make.Now.AddMinutes(20);
        (await guard.IsLockedAsync("10.8.8.8", CancellationToken.None)).Should().BeTrue();

        time.Now = Make.Now.AddMinutes(26);
        (await guard.IsLockedAsync("10.8.8.8", CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public async Task after_the_window_the_old_names_do_not_count_again()
    {
        var time = new FixedTimeProvider(Make.Now);
        var guard = NewGuard(time);
        for (var i = 0; i < 9; i++)
            await guard.RecordFailureAsync("10.9.9.9", $"user-{i}", CancellationToken.None);

        time.Now = Make.Now.AddMinutes(16);
        await guard.RecordFailureAsync("10.9.9.9", "user-new", CancellationToken.None);

        (await guard.IsLockedAsync("10.9.9.9", CancellationToken.None)).Should().BeFalse();
    }

    [Fact]
    public async Task a_custom_limit_is_respected()
    {
        var guard = NewGuard(new FixedTimeProvider(Make.Now), max: 3);
        for (var i = 0; i < 3; i++)
            await guard.RecordFailureAsync("10.10.10.10", $"user-{i}", CancellationToken.None);

        (await guard.IsLockedAsync("10.10.10.10", CancellationToken.None)).Should().BeTrue();
    }
}
