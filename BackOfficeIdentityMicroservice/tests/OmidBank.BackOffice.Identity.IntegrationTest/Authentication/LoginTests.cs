using System.Net;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Authentication;

/// <summary>IssueCaptchaQuery, LoginCommand and LoginChangePasswordCommand: the password step of the login.</summary>
public class LoginTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Captcha_is_a_png_whose_answer_is_kept_in_redis()
    {
        var client = Anonymous();
        var captcha = (await client.GetAsync<CaptchaResponse>(Routes.Auth.Captcha)).ShouldSucceed();

        captcha.Image.Take(4).Should().Equal(0x89, (byte)'P', (byte)'N', (byte)'G');
        (await Auth.CaptchaAsync(client)).Answer.Should().MatchRegex("^[0-9]{4,8}$");
    }

    [Fact]
    public async Task First_login_sends_the_code_then_the_code_unlocks_the_password_change_then_opens_a_session()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();

        var password = (await Auth.LoginAsync(client, user.UserName, TestData.TemporaryPassword)).ShouldSucceed();
        password.MustChangePassword.Should().BeTrue();
        password.OtpExpireTime.Should().BeAfter(DateTime.Now, "the code goes out before the password change, not after");
        password.MaskedMobile.Should().Be($"{user.MobileNumber[..4]}***{user.MobileNumber[^4..]}");

        var code = await Auth.VerifyOtpAsync(client, password.OtpTracker!.Value);
        code.ShouldSucceed().MustChangePassword.Should().BeTrue();
        code.Headers.Contains("Set-Cookie").Should().BeFalse("no session before the new password");

        var changed = await Auth.ChangeTemporaryPasswordAsync(client, password.OtpTracker.Value, TestData.Password);
        var session = changed.ShouldSucceed();
        session.MustChangePassword.Should().BeFalse();
        session.SessionId.Should().BeNull("session-based: the session id is only in the HttpOnly cookie");
        session.SessionExpiresAt.Should().BeAfter(DateTime.Now);
        client.Remember(changed.Headers).SessionId.Should().NotBeNullOrEmpty();

        var me = (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();
        me.UserId.Should().Be(user.Id);
        me.Keys.Should().Equal(PanelPermissionKeys.UsersRead);
        (await SecurityEventsAsync(ESecurityEventType.LoginSuccess, user.Id)).Should().ContainSingle();
        (await SecurityEventsAsync(ESecurityEventType.PasswordChanged, user.Id)).Should().ContainSingle();
    }

    [Fact]
    public async Task Password_change_without_the_sms_code_is_refused_and_the_temporary_password_still_works()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();
        var step = (await Auth.LoginAsync(client, user.UserName, TestData.TemporaryPassword)).ShouldSucceed();

        var refused = await Auth.ChangeTemporaryPasswordAsync(client, step.OtpTracker!.Value, TestData.Password);
        refused.ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginRejected);
        refused.Headers.Contains("Set-Cookie").Should().BeFalse();

        (await Auth.VerifyOtpAsync(client, step.OtpTracker.Value, "000000")).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.OtpWrong);
        (await Auth.ChangeTemporaryPasswordAsync(client, step.OtpTracker.Value, TestData.Password))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginRejected);
        (await SecurityEventsAsync(ESecurityEventType.PasswordChangeFailed, user.Id)).Should().HaveCount(2);

        // The password is unchanged: the temporary one still starts a login.
        (await Auth.LoginAsync(Anonymous(), user.UserName, TestData.TemporaryPassword)).ShouldSucceed();
    }

    [Fact]
    public async Task Password_change_works_only_once_per_login()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();
        var step = (await Auth.LoginAsync(client, user.UserName, TestData.TemporaryPassword)).ShouldSucceed();
        await Auth.VerifyOtpAsync(client, step.OtpTracker!.Value);
        (await Auth.ChangeTemporaryPasswordAsync(client, step.OtpTracker.Value, TestData.Password)).ShouldSucceed();

        (await Auth.ChangeTemporaryPasswordAsync(client, step.OtpTracker.Value, "Another1Pass99"))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginRejected);
    }

    [Fact]
    public async Task Session_cookie_is_http_only_secure_strict_and_opens_the_session_on_its_own()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();
        var step = (await Auth.LoginAsync(client, user.UserName, TestData.TemporaryPassword)).ShouldSucceed();
        await Auth.VerifyOtpAsync(client, step.OtpTracker!.Value);

        var answer = await Auth.ChangeTemporaryPasswordAsync(client, step.OtpTracker.Value, TestData.Password);

        var cookies = answer.Headers.GetValues("Set-Cookie").ToList();
        cookies.Should().ContainSingle(cookie => cookie.StartsWith(PanelSessionCookies.SessionName + "="))
            .Which.Should().ContainAll("httponly", "secure", "samesite=strict", "path=/");
        cookies.Should().ContainSingle(cookie => cookie.StartsWith(PanelSessionCookies.CsrfName + "="))
            .Which.Should().ContainAll("secure", "samesite=strict", "path=/").And.NotContain("httponly");
        cookies.Should().NotContain(cookie => cookie.Contains("domain=", StringComparison.OrdinalIgnoreCase), "__Host- cookies have no Domain");
        cookies.Should().NotContain(cookie => cookie.Contains("expires=", StringComparison.OrdinalIgnoreCase)
            || cookie.Contains("max-age=", StringComparison.OrdinalIgnoreCase), "browser-session cookies: closing the browser drops them");
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed().UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task Wrong_captcha_is_refused_before_the_password_is_checked()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();
        var (token, answer) = await Auth.CaptchaAsync(client);

        (await client.PostAsync<LoginResponse>(Routes.Auth.Login, LoginRequest(user.UserName, token, answer + "1")))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.CaptchaInvalid);
    }

    [Fact]
    public async Task Captcha_answer_works_once()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();
        var (token, answer) = await Auth.CaptchaAsync(client);
        await client.PostAsync<LoginResponse>(Routes.Auth.Login, LoginRequest(user.UserName, token, answer));

        (await client.PostAsync<LoginResponse>(Routes.Auth.Login, LoginRequest(user.UserName, token, answer)))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.CaptchaInvalid);
    }

    [Theory]
    [InlineData("wrong password")]
    [InlineData("unknown user")]
    [InlineData("inactive user")]
    public async Task Every_failed_password_step_gives_the_same_answer(string reason)
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        if (reason == "inactive user")
            (await Admin.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{user.Id}/deactivate")).ShouldSucceed();

        var (userName, password) = reason switch
        {
            "wrong password" => (user.UserName, "Wrong1234pass"),
            "unknown user" => (TestData.UserName("ghost"), TestData.TemporaryPassword),
            _ => (user.UserName, TestData.TemporaryPassword)
        };

        (await Auth.LoginAsync(Anonymous(), userName, password)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginFailed)
            .Body!.Error!.Message.Should().Be(BackOfficeIdentityErrorMessages.LoginFailed);
    }

    [Fact]
    public async Task Unknown_user_name_is_logged_masked()
    {
        var typed = $"Pw{TestData.Next():D6}secret";

        await Auth.LoginAsync(Anonymous(), typed, TestData.TemporaryPassword);

        (await SecurityEventsAsync(ESecurityEventType.LoginFailed)).Should()
            .Contain(e => e.UserName == $"Pw***({typed.Length})")
            .And.NotContain(e => e.UserName == typed);
    }

    [Fact]
    public async Task Fifth_wrong_password_locks_the_user_name_even_for_the_right_password()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        for (var i = 0; i < 5; i++)
            await Auth.LoginAsync(Anonymous(), user.UserName, "Wrong1234pass");

        (await Auth.LoginAsync(Anonymous(), user.UserName, TestData.TemporaryPassword))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginThrottled);
        (await SecurityEventsAsync(ESecurityEventType.UserLocked, user.Id)).Should().ContainSingle();
        (await SecurityEventsAsync(ESecurityEventType.LoginFailed, user.Id)).Should().HaveCount(5);
    }

    [Fact]
    public async Task Parallel_first_failures_of_a_new_user_name_never_fail_with_a_server_error()
    {
        var userName = TestData.UserName("race");

        var answers = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => Auth.LoginAsync(Anonymous(), userName, "Wrong1234pass")));

        answers.Should().AllSatisfy(answer => answer.Status.Should().Be(HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Invalid_request_is_refused_by_the_validator()
    {
        var request = LoginRequest("someone", Guid.Empty, "12345");

        (await Anonymous().PostAsync<LoginResponse>(Routes.Auth.Login, request))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    [Fact]
    public async Task Temporary_password_must_be_replaced_with_a_strong_new_one()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();
        var step = (await Auth.LoginAsync(client, user.UserName, TestData.TemporaryPassword)).ShouldSucceed();
        await Auth.VerifyOtpAsync(client, step.OtpTracker!.Value);

        (await Auth.ChangeTemporaryPasswordAsync(client, step.OtpTracker.Value, "weak"))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await Auth.ChangeTemporaryPasswordAsync(client, step.OtpTracker.Value, TestData.TemporaryPassword))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginRejected);
        (await SecurityEventsAsync(ESecurityEventType.PasswordChangeFailed, user.Id)).Should().HaveCount(2);
    }

    [Fact]
    public async Task Password_change_step_is_refused_when_the_password_is_not_temporary()
    {
        var (user, _) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();
        var step = (await Auth.LoginAsync(client, user.UserName, TestData.Password)).ShouldSucceed();
        step.MustChangePassword.Should().BeFalse();

        (await Auth.ChangeTemporaryPasswordAsync(client, step.OtpTracker!.Value, "Other1234pass"))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginRejected);
    }

    [Fact]
    public async Task Password_change_step_needs_the_device_that_started_the_login()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();
        var step = (await Auth.LoginAsync(client, user.UserName, TestData.TemporaryPassword)).ShouldSucceed();
        await Auth.VerifyOtpAsync(client, step.OtpTracker!.Value);

        (await Auth.ChangeTemporaryPasswordAsync(Anonymous("Another browser"), step.OtpTracker.Value, TestData.Password))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginRejected);
    }

    private static LoginRequest LoginRequest(string userName, Guid captchaToken, string captchaValue) => new()
    {
        UserName = userName,
        Password = TestData.TemporaryPassword,
        CaptchaToken = captchaToken,
        CaptchaValue = captchaValue
    };
}
