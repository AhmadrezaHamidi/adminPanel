using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>
/// Login review item 3: a temporary (or expired) password is replaced only after the right SMS code, so knowing the
/// password alone is not enough to change it without the user's phone.
/// </summary>
public class OtpBeforePasswordChangeTests
{
    private const string RightCode = AuthenticationHarness.RightCode;
    private const string NewPassword = "Brand1New2pass";

    private readonly AuthenticationHarness _harness = new();
    private readonly PanelUser _user = Make.User();   // Make.User(): temporary password, MustChangePassword = true
    private readonly LoginChallenge _challenge;

    public OtpBeforePasswordChangeTests()
    {
        _challenge = LoginChallenge.Open(_user, Make.Browser, Make.Now);
        _harness.Users.RetrieveAsync(_user.Id, Arg.Any<CancellationToken>()).Returns(_user);
        _harness.Challenges.RetrieveAsync(_challenge.Id, Arg.Any<CancellationToken>()).Returns(_challenge);
    }

    private Task<OmidBank.Common.Models.Read.Results.Result<OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response.LoginResponse>> Change(string password = NewPassword) =>
        _harness.Service.ChangeTemporaryPassword(new LoginChangePasswordRequest { OtpTracker = _challenge.Id, NewPassword = password }, CancellationToken.None);

    private Task<OmidBank.Common.Models.Read.Results.Result<OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response.LoginResponse>> Otp(string code) =>
        _harness.Service.VerifyOtp(new LoginOtpRequest { OtpTracker = _challenge.Id, Code = code }, CancellationToken.None);

    [Fact]
    public async Task a_change_without_the_code_is_refused_and_the_password_stays()
    {
        _challenge.SendCode(OtpCode.Of(RightCode), Make.Browser, Make.Now);
        var hashBefore = _user.PasswordHash;

        var result = await Change();

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be(BackOfficeIdentityErrorCodes.LoginRejected);
        _user.MustChangePassword.Should().BeTrue();
        _user.PasswordHash.Should().Be(hashBefore);
        await _harness.Sessions.DidNotReceiveWithAnyArgs().InsertAsync(default!, default);
    }

    [Fact]
    public async Task a_change_after_a_wrong_code_is_still_refused()
    {
        _challenge.SendCode(OtpCode.Of(RightCode), Make.Browser, Make.Now);

        (await Otp("000000")).IsSuccess.Should().BeFalse();
        var result = await Change();

        result.IsSuccess.Should().BeFalse();
        _user.MustChangePassword.Should().BeTrue();
    }

    [Fact]
    public async Task the_right_code_opens_no_session_and_asks_for_the_new_password()
    {
        _challenge.SendCode(OtpCode.Of(RightCode), Make.Browser, Make.Now);

        var result = await Otp(RightCode);

        result.IsSuccess.Should().BeTrue();
        result.Data!.MustChangePassword.Should().BeTrue();
        result.Data.SessionId.Should().BeNull();
        result.Data.OtpTracker.Should().Be(_challenge.Id);
        await _harness.Sessions.DidNotReceiveWithAnyArgs().InsertAsync(default!, default);
    }

    [Fact]
    public async Task the_change_after_the_right_code_replaces_the_password_and_opens_the_session()
    {
        _challenge.SendCode(OtpCode.Of(RightCode), Make.Browser, Make.Now);
        await Otp(RightCode);

        var result = await Change();

        result.IsSuccess.Should().BeTrue();
        result.Data!.SessionId.Should().Be("session-id-value");
        result.Data.MustChangePassword.Should().BeFalse();
        _user.MustChangePassword.Should().BeFalse();
        await _harness.Sessions.ReceivedWithAnyArgs(1).InsertAsync(default!, default);
        // The code was sent once, by the password step; the change sends no SMS.
        await _harness.Sms.DidNotReceiveWithAnyArgs().SendLoginCodeAsync(default!, default!, default);
    }

    [Fact]
    public async Task the_change_works_only_once()
    {
        _challenge.SendCode(OtpCode.Of(RightCode), Make.Browser, Make.Now);
        await Otp(RightCode);
        (await Change()).IsSuccess.Should().BeTrue();

        (await Change("Another1Pass99")).IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task the_login_step_sends_the_code_even_for_a_temporary_password()
    {
        _harness.Users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(_user);

        var result = await _harness.Service.Login(new LoginRequest
        {
            UserName = "m.karimi", Password = Make.TemporaryPassword, CaptchaToken = Guid.NewGuid(), CaptchaValue = "12345"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.MustChangePassword.Should().BeTrue();
        result.Data.OtpExpireTime.Should().NotBeNull();
        await _harness.Sms.ReceivedWithAnyArgs(1).SendLoginCodeAsync(default!, default!, default);
    }
}
