using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Infrastructure.Services.Login;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>Password spraying: many different user names failing from one IP lock that IP's login step.</summary>
public class LoginSprayGuardTests
{
    private readonly AuthenticationHarness _harness = new();

    [Fact]
    public async Task a_locked_ip_is_refused_before_any_user_or_password_is_looked_at()
    {
        _harness.RequestContext.IpAddress.Returns("10.1.1.1");
        _harness.SprayGuard.IsLockedAsync("10.1.1.1", Arg.Any<CancellationToken>()).Returns(true);

        var result = await _harness.Service.Login(Request("someone", "Right-1234"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be(BackOfficeIdentityErrorCodes.LoginThrottled);
        await _harness.Users.DidNotReceiveWithAnyArgs().RetrieveByUserNameAsync(default!, default);
        await _harness.SecurityLog.Received(1).WriteNowAsync(ESecurityEventType.IpLocked, false, null,
            Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task a_wrong_password_is_counted_for_the_ip()
    {
        _harness.RequestContext.IpAddress.Returns("10.1.1.2");
        _harness.Users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((PanelUser?)null);

        await _harness.Service.Login(Request("ghost", "x-1234567"), CancellationToken.None);

        await _harness.SprayGuard.Received(1).RecordFailureAsync("10.1.1.2", Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ten_different_names_lock_the_ip_but_the_same_name_repeated_does_not()
    {
        var time = new FixedTimeProvider(Make.Now);
        var guard = new InMemoryLoginSprayGuard(Options.Create(new LoginOptions()), time);

        for (var i = 0; i < 20; i++)
            await guard.RecordFailureAsync("10.2.2.2", "same-user", CancellationToken.None);
        (await guard.IsLockedAsync("10.2.2.2", CancellationToken.None)).Should().BeFalse();

        for (var i = 0; i < 10; i++)
            await guard.RecordFailureAsync("10.3.3.3", $"user-{i}", CancellationToken.None);
        (await guard.IsLockedAsync("10.3.3.3", CancellationToken.None)).Should().BeTrue();
        (await guard.IsLockedAsync("10.4.4.4", CancellationToken.None)).Should().BeFalse("another IP is not affected");
    }

    [Fact]
    public async Task the_lock_ends_after_the_window_and_zero_turns_it_off()
    {
        var time = new FixedTimeProvider(Make.Now);
        var guard = new InMemoryLoginSprayGuard(Options.Create(new LoginOptions()), time);
        for (var i = 0; i < 10; i++)
            await guard.RecordFailureAsync("10.5.5.5", $"user-{i}", CancellationToken.None);

        time.Now = Make.Now.AddMinutes(16);
        (await guard.IsLockedAsync("10.5.5.5", CancellationToken.None)).Should().BeFalse();

        var off = new InMemoryLoginSprayGuard(Options.Create(new LoginOptions { SprayMaxUserNames = 0 }), time);
        for (var i = 0; i < 50; i++)
            await off.RecordFailureAsync("10.6.6.6", $"user-{i}", CancellationToken.None);
        (await off.IsLockedAsync("10.6.6.6", CancellationToken.None)).Should().BeFalse();
    }

    private static LoginRequest Request(string userName, string password) =>
        new() { UserName = userName, Password = password, CaptchaToken = Guid.NewGuid(), CaptchaValue = "1234" };
}
