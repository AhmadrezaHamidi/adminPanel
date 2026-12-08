using System.Net;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Security;

/// <summary>
/// QA report F-01..F-04 (ESC-01..08, USR-27, USR-41, ARV-08) end to end: an admin with admin.users.write only cannot
/// make, take over, deactivate or log out a superadmin (a user with every admin.* key), nor change their own account
/// through the admin endpoints; a mobile change ends the user's sessions; closing a review keeps the reviewer's access.
/// </summary>
public class PrivilegeEscalationTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    private static readonly string[] AdminKeys =
        [PanelPermissionKeys.UsersRead, PanelPermissionKeys.UsersWrite, PanelPermissionKeys.RolesRead];

    private Task<RoleDetailResponse> SuperRoleAsync() => Given.RoleAsync([.. PanelPermissionKeys.All]);

    [Fact]
    public async Task Admin_cannot_give_themselves_or_a_new_user_the_superadmin_role()
    {
        var super = await SuperRoleAsync();
        var (admin, client) = await Given.SignedInUserAsync(AdminKeys);

        (await client.PutAsync<PanelUserResponse>($"{Routes.PanelUsers}/{admin.Id}/roles",
                new ChangePanelUserRolesRequest { RoleIds = [admin.Roles[0].RoleId, super.Id] }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);
        (await client.PostAsync<PanelUserResponse>(Routes.PanelUsers, Build.PanelUser(super.Id)))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);

        var other = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        (await client.PutAsync<PanelUserResponse>($"{Routes.PanelUsers}/{other.Id}/roles",
                new ChangePanelUserRolesRequest { RoleIds = [super.Id] }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);
    }

    [Fact]
    public async Task Admin_cannot_take_over_deactivate_or_log_out_a_superadmin()
    {
        var victim = await Given.UserAsync(Build.PanelUser((await SuperRoleAsync()).Id));
        var victimClient = await Auth.SignInFirstTimeAsync(victim.UserName, TestData.TemporaryPassword);
        var (_, client) = await Given.SignedInUserAsync(AdminKeys);

        (await client.PutAsync<PanelUserResponse>($"{Routes.PanelUsers}/{victim.Id}", new UpdatePanelUserRequest
            {
                NationalCode = victim.NationalCode, MobileNumber = TestData.Mobile()
            }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);
        (await client.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{victim.Id}/reset-password",
                new ResetPanelUserPasswordRequest { NewPassword = "Taken1234x" }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);
        (await client.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{victim.Id}/deactivate"))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);
        (await client.PostAsync<int>($"{Routes.PanelUsers}/{victim.Id}/revoke-sessions"))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);

        (await victimClient.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();
        (await Admin.GetAsync<PanelUserResponse>($"{Routes.PanelUsers}/{victim.Id}")).ShouldSucceed()
            .MobileNumber.Should().Be(victim.MobileNumber);
    }

    [Fact]
    public async Task A_superadmin_still_manages_another_superadmin()
    {
        var victim = await Given.UserAsync(Build.PanelUser((await SuperRoleAsync()).Id));

        (await Admin.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{victim.Id}/deactivate")).ShouldSucceed();
    }

    [Fact]
    public async Task Admin_cannot_deactivate_reset_or_re_role_their_own_account()
    {
        var (admin, client) = await Given.SignedInUserAsync(AdminKeys);

        (await client.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{admin.Id}/deactivate"))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);
        (await client.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{admin.Id}/reset-password",
                new ResetPanelUserPasswordRequest { NewPassword = "Taken1234x" }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);
        (await client.PutAsync<PanelUserResponse>($"{Routes.PanelUsers}/{admin.Id}/roles",
                new ChangePanelUserRolesRequest { RoleIds = [admin.Roles[0].RoleId] }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();
    }

    [Fact]
    public async Task Changing_the_mobile_ends_the_users_sessions()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        (await Admin.PutAsync<PanelUserResponse>($"{Routes.PanelUsers}/{user.Id}", new UpdatePanelUserRequest
        {
            NationalCode = user.NationalCode, MobileNumber = TestData.Mobile()
        })).ShouldSucceed();

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Closing_a_review_keeps_the_reviewers_own_access_and_a_lesser_reviewer_cannot_revoke_a_superadmin()
    {
        var super = await Given.UserAsync(Build.PanelUser((await SuperRoleAsync()).Id));
        var (_, reviewerClient) = await Given.SignedInUserAsync(PanelPermissionKeys.AccessReviewsDecide);
        var review = (await Admin.PostAsync<AccessReviewResponse>(Routes.AccessReviews, Build.AccessReview())).ShouldSucceed();
        var me = (await Admin.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();
        var superItem = review.Items.First(item => item.PanelUserId == super.Id);

        (await reviewerClient.PostAsync<AccessReviewResponse>($"{Routes.AccessReviews}/{review.Id}/revoke",
                new AccessReviewDecisionRequest { PanelUserId = superItem.PanelUserId, RoleId = superItem.RoleId }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.AccessReviewRejected);

        // Everything else in the shared database stays, except the admin's own items, which nobody decides.
        foreach (var item in review.Items.Where(i => i.PanelUserId != me.UserId))
            (await Admin.PostAsync<AccessReviewResponse>($"{Routes.AccessReviews}/{review.Id}/confirm",
                new AccessReviewDecisionRequest { PanelUserId = item.PanelUserId, RoleId = item.RoleId })).ShouldSucceed();

        (await Admin.PostAsync<AccessReviewResponse>($"{Routes.AccessReviews}/{review.Id}/close")).ShouldSucceed();

        (await Admin.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed().Keys.Should().Contain(PanelPermissionKeys.UsersWrite);
    }
}
