using System.Net;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Authentication;

/// <summary>Step-up (Login:StepUpMinutes): sensitive admin actions need the password again.</summary>
public class StepUpTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    private static object Reset(Guid id) => new { NewPassword = "Reset1234pass" };

    private async Task<(Guid TargetId, ApiClient Client)> AdminLikeAsync()
    {
        var target = await Given.UserAsync(PanelPermissionKeys.UsersWrite);
        var (_, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersWrite);
        client.AutoStepUp = false;
        return (target.Id, client);
    }

    [Fact]
    public async Task A_sensitive_action_without_step_up_is_forbidden_with_the_step_up_code_and_changes_nothing()
    {
        var (target, client) = await AdminLikeAsync();

        (await client.PostAsync<bool>($"{Routes.PanelUsers}/{target}/reset-password", Reset(target)))
            .ShouldFail(HttpStatusCode.Forbidden, RequireStepUpFilter.ErrorCode);

        (await SecurityEventsAsync(ESecurityEventType.PasswordReset, target)).Should().BeEmpty();
    }

    [Fact]
    public async Task After_a_right_password_the_action_works_and_me_shows_the_remaining_time()
    {
        var (target, client) = await AdminLikeAsync();
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed().StepUpExpiresInSeconds.Should().Be(0);

        (await client.PostAsync<int>(Routes.Auth.StepUp, new { Password = TestData.Password })).ShouldSucceed().Should().Be(300);

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed().StepUpExpiresInSeconds.Should().BeInRange(1, 300);
        (await client.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{target}/reset-password", Reset(target))).ShouldSucceed();
    }

    [Fact]
    public async Task A_wrong_password_is_refused_and_logged_and_opens_nothing()
    {
        var (target, client) = await AdminLikeAsync();

        (await client.PostAsync<int>(Routes.Auth.StepUp, new { Password = "Wrong1234pass" })).ShouldFail(HttpStatusCode.BadRequest);

        (await client.PostAsync<bool>($"{Routes.PanelUsers}/{target}/deactivate"))
            .ShouldFail(HttpStatusCode.Forbidden, RequireStepUpFilter.ErrorCode);
        (await SecurityEventsAsync(ESecurityEventType.StepUpFailed)).Should().NotBeEmpty();
    }

    [Fact]
    public async Task Step_up_needs_a_session_and_reads_do_not_need_it()
    {
        (await Anonymous().PostAsync<int>(Routes.Auth.StepUp, new { Password = TestData.Password })).ShouldFail(HttpStatusCode.Unauthorized);

        var (_, client) = await AdminLikeAsync();
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();
    }

    [Fact]
    public async Task Five_wrong_passwords_end_the_session()
    {
        var (_, client) = await AdminLikeAsync();

        for (var i = 0; i < 5; i++)
            (await client.PostAsync<int>(Routes.Auth.StepUp, new { Password = "Wrong1234pass" })).Body!.IsSuccess.Should().BeFalse();

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
    }
}
