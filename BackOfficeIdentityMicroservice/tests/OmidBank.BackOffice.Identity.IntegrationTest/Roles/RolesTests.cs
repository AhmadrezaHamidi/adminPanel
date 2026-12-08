using System.Net;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Roles;

/// <summary>Every role command and query: create, update, activate, get, list, access matrix.</summary>
public class RolesTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    // ── CreateRoleCommand ────────────────────────────────────────────────

    [Fact]
    public async Task Create_grants_permissions_adds_members_and_ends_their_sessions()
    {
        var (member, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        var permissionId = await Given.PermissionIdAsync(PanelPermissionKeys.RolesRead);
        var admin = await Me(Admin);

        var role = (await Create(Build.Role([permissionId], member.UserName))).ShouldSucceed();

        role.Should().BeEquivalentTo(new { Kind = ERoleKind.Role, Status = ERoleStatus.Active, CreatedByUserId = admin.UserId });
        role.PermissionIds.Should().Equal(permissionId);
        role.UserNames.Should().Equal(member.UserName);
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        var again = await Auth.SignInAsync(member.UserName, TestData.Password);
        (await Me(again)).Keys.Should().BeEquivalentTo(PanelPermissionKeys.UsersRead, PanelPermissionKeys.RolesRead);
    }

    [Fact]
    public async Task Create_inactive_role_keeps_its_members_but_grants_nothing()
    {
        var member = await Given.UserAsync(PanelPermissionKeys.UsersRead);

        var role = (await Create(Build.Role([], member.UserName) with { IsActive = false })).ShouldSucceed();

        role.Status.Should().Be(ERoleStatus.Inactive);
        role.UserNames.Should().Equal(member.UserName);
    }

    [Fact]
    public async Task Create_refuses_a_duplicate_title_of_the_same_kind_only()
    {
        var role = await Given.RoleAsync(Build.Role([]));

        (await Create(Build.Role([]) with { PersianTitle = role.PersianTitle }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RoleDuplicated);
        (await Create(Build.Role([]) with { PersianTitle = role.PersianTitle, Kind = ERoleKind.Group })).ShouldSucceed();
    }

    [Fact]
    public async Task Create_refuses_unknown_permissions_and_users()
    {
        (await Create(Build.Role([Guid.NewGuid()]))).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PermissionNotFound);
        (await Create(Build.Role([], TestData.UserName("ghost")))).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PanelUserNotFound);
    }

    [Fact]
    public async Task Create_refuses_a_member_whose_roles_would_mix_scopes()
    {
        var branchRole = await Given.RoleAsync(Build.Role([]) with { Scope = ERoleScope.Branch });
        var member = await Given.UserAsync(Build.PanelUser(branchRole.Id) with { BranchCode = (await Given.BranchAsync()).Code });

        (await Create(Build.Role([], member.UserName) with { Scope = ERoleScope.Company }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RoleRejected);
    }

    [Fact]
    public async Task Create_refuses_an_invalid_form()
    {
        (await Create(Build.Role([]) with { PersianTitle = "" })).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await Create(Build.Role([]) with { Kind = (ERoleKind)99 })).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    // ── UpdateRoleCommand ────────────────────────────────────────────────

    [Fact]
    public async Task Update_replaces_permissions_and_members_and_ends_the_affected_sessions()
    {
        var stays = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var leaves = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var role = await Given.RoleAsync(Build.Role([], stays.UserName, leaves.UserName));
        var staysClient = await Auth.SignInFirstTimeAsync(stays.UserName, TestData.TemporaryPassword);
        var leavesClient = await Auth.SignInFirstTimeAsync(leaves.UserName, TestData.TemporaryPassword);
        var permissionId = await Given.PermissionIdAsync(PanelPermissionKeys.RolesRead);

        var updated = (await Update(UpdateOf(role) with { PermissionIds = [permissionId], UserNames = [stays.UserName] })).ShouldSucceed();

        updated.PermissionIds.Should().Equal(permissionId);
        updated.UserNames.Should().Equal(stays.UserName);
        (await staysClient.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        (await leavesClient.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        (await Admin.GetAsync<PanelUserResponse>($"{Routes.PanelUsers}/{leaves.Id}")).ShouldSucceed()
            .Roles.Should().NotContain(r => r.RoleId == role.Id);
    }

    [Fact]
    public async Task Update_with_the_same_access_keeps_the_members_signed_in()
    {
        var role = await Given.RoleAsync(PanelPermissionKeys.UsersRead);
        var member = await Given.UserAsync(Build.PanelUser(role.Id));
        var client = await Auth.SignInFirstTimeAsync(member.UserName, TestData.TemporaryPassword);

        (await Update(UpdateOf(role) with { PersianTitle = TestData.Title("نام تازه"), UserNames = [member.UserName] })).ShouldSucceed();

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();
    }

    [Fact]
    public async Task Update_refuses_a_duplicate_title_unknown_ids_and_an_unknown_role()
    {
        var role = await Given.RoleAsync(Build.Role([]));
        var other = await Given.RoleAsync(Build.Role([]));

        (await Update(UpdateOf(role) with { PersianTitle = other.PersianTitle }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RoleDuplicated);
        (await Update(UpdateOf(role) with { PermissionIds = [Guid.NewGuid()] }))
            .ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PermissionNotFound);
        (await Update(UpdateOf(role) with { UserNames = [TestData.UserName("ghost")] }))
            .ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PanelUserNotFound);
        (await Update(UpdateOf(role) with { Id = Guid.NewGuid() }))
            .ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.RoleNotFound);
    }

    // ── SetActiveRoleCommand ─────────────────────────────────────────────

    [Fact]
    public async Task Deactivate_takes_the_access_away_and_activate_gives_it_back()
    {
        var (member, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        var roleId = member.Roles[0].RoleId;

        (await SetActive(roleId, false)).ShouldSucceed().Status.Should().Be(ERoleStatus.Inactive);
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);

        (await SetActive(roleId, true)).ShouldSucceed().Status.Should().Be(ERoleStatus.Active);
        (await SetActive(roleId, true)).ShouldSucceed();
        await Auth.SignInAsync(member.UserName, TestData.Password);
        (await SetActive(Guid.NewGuid(), true)).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.RoleNotFound);
    }

    // ── GetRoleQuery / ListRolesQuery / GetRoleAccessMatrixQuery ─────────

    [Fact]
    public async Task Get_answers_the_detail_or_not_found()
    {
        var role = await Given.RoleAsync(PanelPermissionKeys.UsersRead);

        (await Admin.GetAsync<RoleDetailResponse>($"{Routes.Roles}/{role.Id}")).ShouldSucceed().Should().BeEquivalentTo(role);
        (await Admin.GetAsync<RoleDetailResponse>($"{Routes.Roles}/{Guid.NewGuid()}"))
            .ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.RoleNotFound);
    }

    [Fact]
    public async Task List_searches_within_one_kind()
    {
        var group = await Given.RoleAsync(Build.Role([]) with { Kind = ERoleKind.Group });

        (await List($"kind=Group&term={group.PersianTitle}")).Items.Should().ContainSingle().Which.Id.Should().Be(group.Id);
        (await List($"kind=Role&term={group.PersianTitle}")).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Access_matrix_shows_which_role_grants_which_permission()
    {
        var role = await Given.RoleAsync(PanelPermissionKeys.UsersRead);
        var permissionId = await Given.PermissionIdAsync(PanelPermissionKeys.UsersRead);

        var matrix = (await Admin.GetAsync<RoleAccessMatrixResponse>(Routes.RoleMatrix)).ShouldSucceed();

        matrix.Permissions.Should().Contain(p => p.Id == permissionId);
        matrix.Roles.Should().ContainSingle(r => r.Id == role.Id).Which.PermissionIds.Should().Equal(permissionId);
    }

    private Task<ApiResponse<RoleDetailResponse>> Create(CreateRoleRequest request) => Admin.PostAsync<RoleDetailResponse>(Routes.Roles, request);

    private Task<ApiResponse<RoleDetailResponse>> Update(UpdateRoleRequest request) =>
        Admin.PutAsync<RoleDetailResponse>($"{Routes.Roles}/{request.Id}", request);

    private Task<ApiResponse<RoleDetailResponse>> SetActive(Guid id, bool active) =>
        Admin.PostAsync<RoleDetailResponse>($"{Routes.Roles}/{id}/{(active ? "activate" : "deactivate")}");

    private async Task<PagedResponse<RoleResponse>> List(string query) =>
        (await Admin.GetAsync<PagedResponse<RoleResponse>>($"{Routes.Roles}?{query}")).ShouldSucceed();

    private static async Task<PanelAccessResponse> Me(ApiClient client) =>
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed();

    private static UpdateRoleRequest UpdateOf(RoleDetailResponse role) => new()
    {
        Id = role.Id,
        PersianTitle = role.PersianTitle,
        Title = role.Title,
        PermissionIds = role.PermissionIds,
        UserNames = role.UserNames
    };
}
