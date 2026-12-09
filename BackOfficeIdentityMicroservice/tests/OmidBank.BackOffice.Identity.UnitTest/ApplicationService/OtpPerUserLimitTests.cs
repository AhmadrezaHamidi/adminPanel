using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Authentication;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Domain.OtpThrottles;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>
/// Login review item 2: wrong SMS codes are counted on the user, not the challenge, the login SMS per day are capped,
/// only a full login resets both, and the lock is a security event.
/// </summary>
public class OtpPerUserLimitTests
{
    private const string Password = "NewPass123";

    private readonly AuthenticationHarness _harness = new();
    private readonly PanelUser _user;
    private readonly OtpThrottle _throttle;

    public OtpPerUserLimitTests()
    {
        _user = Make.User();
        _user.ReplaceTemporaryPassword(PlainPassword.Of(Password), Make.Hasher, Make.Now);
        _harness.Users.RetrieveAsync(_user.Id, Arg.Any<CancellationToken>()).Returns(_user);
        _harness.Users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(_user);
        _throttle = OtpThrottle.Start(_user.Id, Make.Now);
        _harness.OtpThrottles.RetrieveAsync(_user.Id, Arg.Any<CancellationToken>()).Returns(_throttle);
    }

    private AuthenticationService Service => _harness.Service;

    [Fact]
    public async Task ten_wrong_codes_across_challenges_lock_the_user_and_log_it()
    {
        Result<LoginResponse> last = null!;
        for (var i = 0; i < 10; i++)
        {
            var challenge = i % LoginChallenge.MaxFails == 0 ? ChallengeWithCodeSent() : _current!;
            last = await Service.VerifyOtp(new LoginOtpRequest { OtpTracker = challenge.Id, Code = "000000" }, CancellationToken.None);
        }

        last.Error!.Code.Should().Be(BackOfficeIdentityErrorCodes.OtpUserLocked);
        last.Data!.RetryAfterSeconds.Should().Be(30 * 60);
        _throttle.IsLocked(Make.Now).Should().BeTrue();
        await _harness.SecurityLog.Received(1).AddAsync(ESecurityEventType.OtpLocked, false, _user.Id, "m.***(8)",
            Arg.Is<string>(reason => reason.Contains("10 wrong codes")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task the_right_password_does_not_open_a_locked_user()
    {
        Lock();

        var result = await Service.Login(LoginWith(Password), CancellationToken.None);

        result.Error!.Code.Should().Be(BackOfficeIdentityErrorCodes.OtpUserLocked);
        result.Data!.RetryAfterSeconds.Should().Be(30 * 60);
        await _harness.Sms.DidNotReceiveWithAnyArgs().SendLoginCodeAsync(default!, default!, default);
        await _harness.Challenges.DidNotReceiveWithAnyArgs().InsertAsync(default!, default);
    }

    [Fact]
    public async Task a_locked_user_code_is_not_even_tried()
    {
        var challenge = ChallengeWithCodeSent();
        Lock();

        var result = await Service.VerifyOtp(new LoginOtpRequest { OtpTracker = challenge.Id, Code = AuthenticationHarness.RightCode }, CancellationToken.None);

        result.Error!.Code.Should().Be(BackOfficeIdentityErrorCodes.OtpUserLocked);
        challenge.Status.Should().Be(ELoginChallengeStatus.Pending);
    }

    [Fact]
    public async Task the_right_password_does_not_reset_the_wrong_codes()
    {
        for (var i = 0; i < 9; i++)
            _throttle.RecordWrongCode(OtpThrottlePolicy.Default, Make.Now);

        (await Service.Login(LoginWith(Password), CancellationToken.None)).IsSuccess.Should().BeTrue();

        _throttle.WrongCodes.Should().Be(9);
        _throttle.SmsSent.Should().Be(1);
    }

    [Fact]
    public async Task a_full_login_resets_wrong_codes_and_sms()
    {
        for (var i = 0; i < 9; i++)
            _throttle.RecordWrongCode(OtpThrottlePolicy.Default, Make.Now);
        var challenge = ChallengeWithCodeSent();
        _throttle.RecordSms(OtpThrottlePolicy.Default, Make.Now);

        var result = await Service.VerifyOtp(new LoginOtpRequest { OtpTracker = challenge.Id, Code = AuthenticationHarness.RightCode }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _throttle.WrongCodes.Should().Be(0);
        _throttle.SmsSent.Should().Be(0);
        await _harness.OtpThrottles.Received().UpdateAsync(_throttle, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task the_daily_sms_cap_refuses_the_login_without_sending()
    {
        for (var i = 0; i < 10; i++)
            _throttle.RecordSms(OtpThrottlePolicy.Default, Make.Now);

        var result = await Service.Login(LoginWith(Password), CancellationToken.None);

        result.Error!.Code.Should().Be(BackOfficeIdentityErrorCodes.OtpDailySmsLimit);
        result.Data!.RetryAfterSeconds.Should().BeGreaterThan(0);
        await _harness.Sms.DidNotReceiveWithAnyArgs().SendLoginCodeAsync(default!, default!, default);
    }

    [Fact]
    public async Task reaching_the_daily_sms_cap_is_logged_once()
    {
        for (var i = 0; i < 9; i++)
            _throttle.RecordSms(OtpThrottlePolicy.Default, Make.Now);

        (await Service.Login(LoginWith(Password), CancellationToken.None)).IsSuccess.Should().BeTrue();

        await _harness.SecurityLog.Received(1).AddAsync(ESecurityEventType.OtpLocked, false, _user.Id, "m.***(8)",
            Arg.Is<string>(reason => reason.Contains("daily SMS limit")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task the_limits_come_from_configuration()
    {
        _harness.LoginOptions.OtpMaxSmsPerDay = 1;

        (await Service.Login(LoginWith(Password), CancellationToken.None)).IsSuccess.Should().BeTrue();
        var second = await Service.Login(LoginWith(Password), CancellationToken.None);

        second.Error!.Code.Should().Be(BackOfficeIdentityErrorCodes.OtpDailySmsLimit);
    }

    private LoginChallenge? _current;

    private LoginChallenge ChallengeWithCodeSent()
    {
        var challenge = LoginChallenge.Open(_user, Make.Browser, Make.Now);
        challenge.SendCode(OtpCode.Of(AuthenticationHarness.RightCode), Make.Browser, Make.Now);
        _harness.Challenges.RetrieveAsync(challenge.Id, Arg.Any<CancellationToken>()).Returns(challenge);
        return _current = challenge;
    }

    private void Lock()
    {
        for (var i = 0; i < 10; i++)
            _throttle.RecordWrongCode(OtpThrottlePolicy.Default, Make.Now);
    }

    private static LoginRequest LoginWith(string password) => new()
    {
        UserName = "m.karimi",
        Password = password,
        CaptchaToken = Guid.NewGuid(),
        CaptchaValue = "12345"
    };
}
