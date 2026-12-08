using System.Net;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Authentication;

/// <summary>LogoutCommand, ChangeMyPasswordCommand and the concurrent session limit (SESS-09).</summary>
public class SessionTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    private const string NewPassword = "Next1234pass";

    [Fact]
    public async Task Logout_ends_the_session_and_clears_the_cookie()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        var answer = await client.PostAsync<bool>(Routes.Auth.Logout);

        answer.ShouldSucceed().Should().BeTrue();
        answer.Headers.GetValues("Set-Cookie").Should().Contain(cookie => cookie.StartsWith(PanelSessionCookies.SessionName + "=;"))
            .And.Contain(cookie => cookie.StartsWith(PanelSessionCookies.CsrfName + "=;"));
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        (await SecurityEventsAsync(ESecurityEventType.Logout, user.Id)).Should().ContainSingle();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong-value")]
    public async Task Post_without_the_matching_csrf_header_is_forbidden_and_changes_nothing(string? header)
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        var forged = Anonymous().WithSession(client.SessionId!, client.Csrf);
        forged.Http.DefaultRequestHeaders.Remove(PanelSessionCookies.CsrfHeader);

        using var request = new HttpRequestMessage(HttpMethod.Post, Routes.Auth.Logout);
        request.Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        if (header is not null)
            request.Headers.Add(PanelSessionCookies.CsrfHeader, header);
        var answer = await forged.Http.SendAsync(request);

        answer.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed().UserId.Should().Be(user.Id);
    }

    [Fact]
    public async Task Logout_needs_a_session()
    {
        (await Anonymous().PostAsync<bool>(Routes.Auth.Logout)).ShouldFail(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task New_login_ends_the_older_session_beyond_the_limit()
    {
        var (user, first) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        var second = await Auth.SignInAsync(user.UserName, TestData.Password);

        (await first.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        (await second.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();
        (await SecurityEventsAsync(ESecurityEventType.SessionRevoked, user.Id)).Should()
            .Contain(e => e.Reason!.StartsWith("ConcurrentLimit"));
    }

    [Fact]
    public async Task Changing_my_password_ends_every_session_and_only_the_new_password_signs_in()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        (await ChangeMyPassword(client, TestData.Password, NewPassword)).ShouldSucceed().Should().BeTrue();

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        (await Auth.LoginAsync(Anonymous(), user.UserName, TestData.Password)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginFailed);
        await Auth.SignInAsync(user.UserName, NewPassword);
        (await SecurityEventsAsync(ESecurityEventType.PasswordChanged, user.Id)).Should().HaveCount(2);
    }

    [Theory]
    [InlineData("Wrong1234pass", NewPassword, BackOfficeIdentityErrorCodes.PanelUserRejected)]
    [InlineData(TestData.Password, TestData.Password, BackOfficeIdentityErrorCodes.PanelUserRejected)]
    [InlineData(TestData.Password, TestData.TemporaryPassword, BackOfficeIdentityErrorCodes.PanelUserRejected)]
    [InlineData(TestData.Password, "weak", BackOfficeIdentityErrorCodes.RequestInvalid)]
    public async Task Changing_my_password_is_refused(string current, string next, string code)
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        (await ChangeMyPassword(client, current, next)).ShouldFail(HttpStatusCode.BadRequest, code);

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();
        (await SecurityEventsAsync(ESecurityEventType.PasswordChangeFailed, user.Id)).Should().ContainSingle();
    }

    [Fact]
    public async Task Changing_my_password_needs_a_session()
    {
        (await ChangeMyPassword(Anonymous(), TestData.Password, NewPassword)).ShouldFail(HttpStatusCode.Unauthorized);
    }

    private static Task<ApiResponse<bool>> ChangeMyPassword(ApiClient client, string current, string next) =>
        client.PostAsync<bool>(Routes.Auth.MyPassword, new ChangeMyPasswordRequest { CurrentPassword = current, NewPassword = next });
}
