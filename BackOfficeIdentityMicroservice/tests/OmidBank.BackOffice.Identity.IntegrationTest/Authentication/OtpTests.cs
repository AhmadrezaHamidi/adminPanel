using System.Net;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Authentication;

/// <summary>LoginOtpCommand and ResendLoginOtpCommand: the SMS step of the login (AUTH-06).</summary>
public class OtpTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Theory]
    [InlineData("000000")]
    [InlineData("abc")]
    public async Task Wrong_code_is_refused_and_logged(string code)
    {
        var (client, tracker, userId) = await CodeSentAsync();

        (await Auth.VerifyOtpAsync(client, tracker, code)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.OtpWrong);
        (await SecurityEventsAsync(ESecurityEventType.OtpFailed, userId)).Should().ContainSingle();
    }

    [Fact]
    public async Task Challenge_locks_after_the_last_wrong_code_and_then_refuses_the_right_one()
    {
        var (client, tracker, _) = await CodeSentAsync();
        for (var i = 1; i < LoginChallenge.MaxFails; i++)
            await Auth.VerifyOtpAsync(client, tracker, "000000");

        (await Auth.VerifyOtpAsync(client, tracker, "000000")).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.OtpLocked);
        (await Auth.VerifyOtpAsync(client, tracker)).Status.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Code_works_once()
    {
        var (client, tracker, _) = await CodeSentAsync();
        (await Auth.VerifyOtpAsync(client, tracker)).ShouldSucceed();

        (await Auth.VerifyOtpAsync(client, tracker)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginRejected);
    }

    [Fact]
    public async Task Parallel_right_codes_open_exactly_one_session()
    {
        var (client, tracker, _) = await CodeSentAsync();

        var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => Auth.VerifyOtpAsync(client, tracker)));

        answers.Count(answer => answer.Body?.IsSuccess == true).Should().Be(1);
        answers.Should().AllSatisfy(answer => answer.Status.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.BadRequest));
    }

    [Fact]
    public async Task Code_is_refused_from_another_device()
    {
        var (_, tracker, _) = await CodeSentAsync();

        (await Auth.VerifyOtpAsync(Anonymous("Another browser"), tracker)).ShouldFail(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Right_code_of_a_temporary_password_opens_no_session_until_the_password_is_replaced()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();
        var step = (await Auth.LoginAsync(client, user.UserName, TestData.TemporaryPassword)).ShouldSucceed();

        var answer = await Auth.VerifyOtpAsync(client, step.OtpTracker!.Value);

        answer.ShouldSucceed().MustChangePassword.Should().BeTrue();
        answer.Headers.Contains("Set-Cookie").Should().BeFalse();
        (await client.GetAsync<OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response.PanelAccessResponse>(Routes.Me))
            .Status.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Too_long_code_is_an_invalid_request()
    {
        var (client, tracker, _) = await CodeSentAsync();

        (await Auth.VerifyOtpAsync(client, tracker, "123456789")).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    [Fact]
    public async Task Unknown_tracker_is_an_expired_login()
    {
        (await Auth.VerifyOtpAsync(Anonymous(), Guid.NewGuid())).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginRejected);
        (await Resend(Anonymous(), Guid.NewGuid())).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginRejected);
    }

    [Fact]
    public async Task Resend_within_the_interval_is_refused()
    {
        var (client, tracker, _) = await CodeSentAsync();

        (await Resend(client, tracker)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginRejected);
    }

    [Fact]
    public async Task Resend_needs_a_tracker()
    {
        (await Resend(Anonymous(), Guid.Empty)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    /// <summary>A user with a permanent password whose code has just been sent.</summary>
    private async Task<(ApiClient Client, Guid Tracker, Guid UserId)> CodeSentAsync()
    {
        var (user, _) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        var client = Anonymous();
        var step = (await Auth.LoginAsync(client, user.UserName, TestData.Password)).ShouldSucceed();
        return (client, step.OtpTracker!.Value, user.Id);
    }

    private static Task<ApiResponse<LoginResponse>> Resend(ApiClient client, Guid tracker) =>
        client.PostAsync<LoginResponse>(Routes.Auth.ResendOtp, new ResendLoginOtpRequest { OtpTracker = tracker });
}
