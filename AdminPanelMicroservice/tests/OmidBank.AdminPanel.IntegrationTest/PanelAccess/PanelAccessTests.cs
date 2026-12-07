using System.Net;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Roles.Response;
using OmidBank.AdminPanel.Core.Domain.Roles;
using OmidBank.AdminPanel.Endpoints.WebApi.Security;
using OmidBank.AdminPanel.IntegrationTest.Infrastructure;
using OmidBank.AdminPanel.Resource.Globals.Errors;

namespace OmidBank.AdminPanel.IntegrationTest.PanelAccess;

/// <summary>ResolvePanelAccessQuery (panel-access/me): token → session → device → user → roles → keys and scope.</summary>
public class PanelAccessTests(AdminPanelApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Me_answers_the_user_its_keys_and_a_global_scope()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead, PanelPermissionKeys.RolesRead);

        var me = (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();

        me.UserId.Should().Be(user.Id);
        me.UserName.Should().Be(user.UserName);
        me.Keys.Should().BeEquivalentTo(PanelPermissionKeys.UsersRead, PanelPermissionKeys.RolesRead);
        me.ScopeType.Should().Be(ERoleScope.Global);
        me.ScopeId.Should().BeNull();
        me.MustChangePassword.Should().BeFalse();
    }

    [Fact]
    public async Task Branch_role_scopes_the_user_to_the_user_branch()
    {
        var role = await Given.RoleAsync(Build.Role([await Given.PermissionIdAsync(PanelPermissionKeys.UsersRead)]) with
        {
            Scope = ERoleScope.Branch
        });
        var branch = await Given.BranchAsync("شعبه مرکزی");
        var user = await Given.UserAsync(Build.PanelUser(role.Id) with { BranchCode = branch.Code });
        var client = await Auth.SignInFirstTimeAsync(user.UserName, TestData.TemporaryPassword);

        var me = (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();

        me.ScopeType.Should().Be(ERoleScope.Branch);
        me.ScopeId.Should().Be(branch.Code);
        me.BranchName.Should().Be("شعبه مرکزی");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-jwt")]
    public async Task Missing_or_malformed_token_is_unauthorized(string? token)
    {
        var client = Anonymous();
        if (token is not null)
            client.WithToken(token);

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized, AdminPanelErrorCodes.Unauthorized);
    }

    [Fact]
    public async Task Token_from_another_browser_is_refused()
    {
        var (_, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        var stolen = Anonymous("Another browser").WithToken(client.Token!);

        (await stolen.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized, AdminPanelErrorCodes.SessionInvalid);
    }

    [Fact]
    public async Task Facility_may_forward_the_browser_user_agent()
    {
        var (_, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        var facility = Anonymous("Facility server").WithToken(client.Token!);
        facility.Http.DefaultRequestHeaders.Add(HttpRequestContext.ClientUserAgentHeader, ApiClient.DefaultUserAgent);

        (await facility.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();
    }

    [Fact]
    public async Task Deactivated_user_loses_access()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        (await Admin.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{user.Id}/deactivate")).ShouldSucceed();

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Deactivated_role_takes_its_access_away()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        (await Admin.PostAsync<RoleDetailResponse>($"{Routes.Roles}/{user.Roles[0].RoleId}/deactivate")).ShouldSucceed();

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Deactivated_permission_drops_its_key_at_once_without_ending_the_session()
    {
        var permission = (await Admin.PostAsync<PermissionResponse>(Routes.Permissions, Build.Permission())).ShouldSucceed();
        var role = await Given.RoleAsync(Build.Role([permission.Id, await Given.PermissionIdAsync(PanelPermissionKeys.UsersRead)]));
        var user = await Given.UserAsync(Build.PanelUser(role.Id));
        var client = await Auth.SignInFirstTimeAsync(user.UserName, TestData.TemporaryPassword);

        (await Admin.PostAsync<PermissionResponse>($"{Routes.Permissions}/{permission.Id}/deactivate")).ShouldSucceed();

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed().Keys.Should().Equal(PanelPermissionKeys.UsersRead);
    }
}
