using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Response;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Enums;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using StackExchange.Redis;

namespace OmidBank.BackOffice.Identity.IntegrationTest.PanelUsers;

/// <summary>Every panel user command and query: create, update, roles, activate, reset password, revoke sessions, get, list.</summary>
public class PanelUsersTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    // ── CreatePanelUserCommand ───────────────────────────────────────────

    [Fact]
    public async Task Create_registers_the_user_with_a_temporary_password_and_its_roles()
    {
        var role = await Given.RoleAsync(PanelPermissionKeys.UsersRead);
        var request = Build.PanelUser(role.Id) with { Email = "user@omidbank.ir", UserCode = "U123" };

        var user = (await Admin.PostAsync<PanelUserResponse>(Routes.PanelUsers, request)).ShouldSucceed();

        user.Should().BeEquivalentTo(new
        {
            request.UserName, request.NationalCode, request.MobileNumber, request.Email, request.UserCode,
            Status = EPanelUserStatus.Active, MustChangePassword = true
        });
        user.Roles.Should().ContainSingle().Which.RoleId.Should().Be(role.Id);
        (await Get(user.Id)).ShouldSucceed().Should().BeEquivalentTo(user, o => o.Excluding(u => u.ModifiedAt));
    }

    [Theory]
    [InlineData("user name")]
    [InlineData("mobile")]
    [InlineData("national code")]
    public async Task Create_refuses_a_duplicate(string field)
    {
        var existing = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var request = Build.PanelUser(existing.Roles[0].RoleId);
        request = field switch
        {
            "user name" => request with { UserName = existing.UserName.ToUpperInvariant() },
            "mobile" => request with { MobileNumber = existing.MobileNumber },
            _ => request with { NationalCode = existing.NationalCode }
        };

        (await Create(request)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserDuplicated);
    }

    [Theory]
    [InlineData("admin", null, null)]
    [InlineData("a b", null, null)]
    [InlineData(null, "1234567890", null)]
    [InlineData(null, null, "0812345678")]
    public async Task Create_refuses_invalid_identity_fields(string? userName, string? nationalCode, string? mobile)
    {
        var request = Build.PanelUser(await RoleIdAsync());
        request = request with
        {
            UserName = userName ?? request.UserName,
            NationalCode = nationalCode ?? request.NationalCode,
            MobileNumber = mobile ?? request.MobileNumber
        };

        (await Create(request)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    [Fact]
    public async Task Create_refuses_a_weak_password_and_a_user_without_roles()
    {
        (await Create(Build.PanelUser(await RoleIdAsync()) with { Password = "12345678" }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await Create(Build.PanelUser())).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    [Theory]
    [InlineData(EIdentityMatch.NotMatched, BackOfficeIdentityErrorCodes.ShahkarMismatch)]
    [InlineData(EIdentityMatch.Unavailable, BackOfficeIdentityErrorCodes.ShahkarUnavailable)]
    public async Task Create_needs_shahkar_to_match_the_mobile_to_the_national_code(EIdentityMatch match, string code)
    {
        var request = Build.PanelUser(await RoleIdAsync());
        Factory.Shahkar.Answer(request.MobileNumber, match);

        (await Create(request)).ShouldFail(HttpStatusCode.BadRequest, code);
    }

    [Fact]
    public async Task Create_refuses_unknown_inactive_or_group_roles()
    {
        (await Create(Build.PanelUser(Guid.NewGuid()))).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.RoleNotFound);

        var inactive = await Given.RoleAsync(Build.Role([]) with { IsActive = false });
        (await Create(Build.PanelUser(inactive.Id))).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);

        var group = await Given.RoleAsync(Build.Role([]) with { Kind = ERoleKind.Group });
        (await Create(Build.PanelUser(group.Id))).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    [Fact]
    public async Task Create_needs_a_branch_for_a_branch_role()
    {
        var branchRole = await Given.RoleAsync(Build.Role([]) with { Scope = ERoleScope.Branch });

        (await Create(Build.PanelUser(branchRole.Id))).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    [Fact]
    public async Task Create_assigns_an_active_application_only()
    {
        var application = (await Admin.PostAsync<ApplicationResponse>(Routes.Applications, Build.Application())).ShouldSucceed();
        var roleId = await RoleIdAsync();

        (await Create(Build.PanelUser(roleId) with { ApplicationId = application.Id })).ShouldSucceed()
            .ApplicationId.Should().Be(application.Id);
        (await Create(Build.PanelUser(roleId) with { ApplicationId = Guid.NewGuid() }))
            .ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.ApplicationNotFound);

        (await Admin.PostAsync<ApplicationResponse>($"{Routes.Applications}/{application.Id}/deactivate")).ShouldSucceed();
        (await Create(Build.PanelUser(roleId) with { ApplicationId = application.Id }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserRejected);
    }

    // ── UpdatePanelUserCommand ───────────────────────────────────────────

    [Fact]
    public async Task Update_changes_the_profile_the_name_and_the_identity()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var request = UpdateOf(user) with
        {
            UserName = TestData.UserName("renamed"),
            FullName = "نام تازه",
            NationalCode = TestData.NationalCode(),
            MobileNumber = TestData.Mobile()
        };

        var updated = (await Update(request)).ShouldSucceed();

        updated.Should().BeEquivalentTo(new { request.UserName, request.FullName, request.NationalCode, request.MobileNumber });
    }

    [Fact]
    public async Task Update_refuses_a_taken_or_reserved_name_and_a_mismatched_identity()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var other = await Given.UserAsync(PanelPermissionKeys.UsersRead);

        (await Update(UpdateOf(user) with { UserName = other.UserName }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserDuplicated);
        (await Update(UpdateOf(user) with { UserName = "root" }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await Update(UpdateOf(user) with { MobileNumber = other.MobileNumber }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PanelUserDuplicated);

        var mobile = TestData.Mobile();
        Factory.Shahkar.Answer(mobile, EIdentityMatch.NotMatched);
        (await Update(UpdateOf(user) with { MobileNumber = mobile }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.ShahkarMismatch);
    }

    [Fact]
    public async Task Update_of_an_unknown_user_is_not_found()
    {
        var request = UpdateOf(await Given.UserAsync(PanelPermissionKeys.UsersRead)) with { Id = Guid.NewGuid() };

        (await Update(request)).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PanelUserNotFound);
    }

    // ── ChangePanelUserRolesCommand ──────────────────────────────────────

    [Fact]
    public async Task Change_roles_replaces_them_and_ends_the_sessions()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        var role = await Given.RoleAsync(PanelPermissionKeys.RolesRead);

        var changed = (await ChangeRoles(user.Id, role.Id)).ShouldSucceed();

        changed.Roles.Should().ContainSingle().Which.RoleId.Should().Be(role.Id);
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        var again = await Auth.SignInAsync(user.UserName, TestData.Password);
        (await again.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldSucceed().Keys.Should().Equal(PanelPermissionKeys.RolesRead);
        (await SecurityEventsAsync(ESecurityEventType.SessionRevoked, user.Id)).Should().Contain(e => e.Reason!.StartsWith("AccessChanged"));
    }

    [Fact]
    public async Task Change_roles_refuses_unknown_roles_no_roles_and_a_past_end()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);

        (await ChangeRoles(user.Id, Guid.NewGuid())).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.RoleNotFound);
        (await ChangeRoles(user.Id)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await Admin.PutAsync<PanelUserResponse>($"{Routes.PanelUsers}/{user.Id}/roles",
                new ChangePanelUserRolesRequest { RoleIds = [user.Roles[0].RoleId], ValidUntil = DateTime.Now.AddDays(-1) }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await ChangeRoles(Guid.NewGuid(), user.Roles[0].RoleId)).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PanelUserNotFound);
    }

    // ── SetActivePanelUserCommand ────────────────────────────────────────

    [Fact]
    public async Task Deactivate_ends_the_sessions_and_activate_lets_the_user_back_in()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        (await SetActive(user.Id, false)).ShouldSucceed().Status.Should().Be(EPanelUserStatus.Inactive);
        (await SetActive(user.Id, false)).ShouldSucceed();
        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        (await Auth.LoginAsync(Anonymous(), user.UserName, TestData.Password)).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.LoginFailed);

        (await SetActive(user.Id, true)).ShouldSucceed().Status.Should().Be(EPanelUserStatus.Active);
        await Auth.SignInAsync(user.UserName, TestData.Password);
        (await SecurityEventsAsync(ESecurityEventType.UserStatusChanged, user.Id)).Select(e => e.Reason)
            .Should().BeEquivalentTo("deactivated", "activated");
    }

    [Fact]
    public async Task Set_active_of_an_unknown_user_is_not_found()
    {
        (await SetActive(Guid.NewGuid(), false)).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PanelUserNotFound);
    }

    // ── ResetPanelUserPasswordCommand ────────────────────────────────────

    [Fact]
    public async Task Reset_password_makes_it_temporary_and_ends_the_sessions()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);

        (await ResetPassword(user.Id, "Reset1234pass")).ShouldSucceed().MustChangePassword.Should().BeTrue();

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        await Auth.SignInFirstTimeAsync(user.UserName, "Reset1234pass", "After1234pass");
        (await SecurityEventsAsync(ESecurityEventType.PasswordReset, user.Id)).Should().ContainSingle();
    }

    [Fact]
    public async Task Reset_password_refuses_a_weak_one_and_an_unknown_user()
    {
        var user = await Given.UserAsync(PanelPermissionKeys.UsersRead);

        (await ResetPassword(user.Id, "weak")).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await ResetPassword(Guid.NewGuid(), "Reset1234pass")).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PanelUserNotFound);
    }

    // ── RevokePanelUserSessionsCommand ───────────────────────────────────

    [Fact]
    public async Task Revoke_sessions_ends_them_and_announces_the_user_on_redis()
    {
        var (user, client) = await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead);
        var announced = await AnnouncedAsync(user.Id);

        (await Admin.PostAsync<int>($"{Routes.PanelUsers}/{user.Id}/revoke-sessions")).ShouldSucceed().Should().Be(1);

        (await client.GetAsync<PanelAccessResponse>(Routes.Me)).ShouldFail(HttpStatusCode.Unauthorized);
        await announced.WaitAsync(TimeSpan.FromSeconds(10));
        (await Admin.PostAsync<int>($"{Routes.PanelUsers}/{user.Id}/revoke-sessions")).ShouldSucceed().Should().Be(0);
    }

    [Fact]
    public async Task Revoke_sessions_of_an_unknown_user_is_not_found()
    {
        (await Admin.PostAsync<int>($"{Routes.PanelUsers}/{Guid.NewGuid()}/revoke-sessions"))
            .ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PanelUserNotFound);
    }

    // ── GetPanelUserQuery / ListPanelUsersQuery ──────────────────────────

    [Fact]
    public async Task Get_of_an_unknown_user_is_not_found()
    {
        (await Get(Guid.NewGuid())).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PanelUserNotFound);
    }

    [Fact]
    public async Task List_searches_filters_and_pages()
    {
        var active = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        var inactive = await Given.UserAsync(PanelPermissionKeys.UsersRead);
        await SetActive(inactive.Id, false);

        var byName = await List($"term={active.UserName}");
        byName.Items.Should().ContainSingle().Which.Id.Should().Be(active.Id);
        (await List($"term={active.MobileNumber}")).Items.Should().ContainSingle();
        (await List($"term={inactive.UserName}&isActive=true")).Items.Should().BeEmpty();
        (await List($"term={inactive.UserName}&isActive=false")).Items.Should().ContainSingle();

        var page = await List("page=2&pageSize=1");
        page.Should().BeEquivalentTo(new { Page = 2, PageSize = 1 });
        page.Items.Should().ContainSingle();
        page.Total.Should().BeGreaterThan(1);
    }

    [Fact]
    public async Task List_refuses_a_page_size_beyond_the_limit()
    {
        (await Admin.GetAsync<PagedResponse<PanelUserResponse>>($"{Routes.PanelUsers}?pageSize=1000"))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    private async Task<Guid> RoleIdAsync() => (await Given.RoleAsync(PanelPermissionKeys.UsersRead)).Id;

    private Task<ApiResponse<PanelUserResponse>> Create(CreatePanelUserRequest request) =>
        Admin.PostAsync<PanelUserResponse>(Routes.PanelUsers, request);

    private Task<ApiResponse<PanelUserResponse>> Update(UpdatePanelUserRequest request) =>
        Admin.PutAsync<PanelUserResponse>($"{Routes.PanelUsers}/{request.Id}", request);

    private Task<ApiResponse<PanelUserResponse>> ChangeRoles(Guid id, params Guid[] roleIds) =>
        Admin.PutAsync<PanelUserResponse>($"{Routes.PanelUsers}/{id}/roles", new ChangePanelUserRolesRequest { RoleIds = roleIds });

    private Task<ApiResponse<PanelUserResponse>> SetActive(Guid id, bool active) =>
        Admin.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{id}/{(active ? "activate" : "deactivate")}");

    private Task<ApiResponse<PanelUserResponse>> ResetPassword(Guid id, string password) =>
        Admin.PostAsync<PanelUserResponse>($"{Routes.PanelUsers}/{id}/reset-password", new ResetPanelUserPasswordRequest { NewPassword = password });

    private Task<ApiResponse<PanelUserResponse>> Get(Guid id) => Admin.GetAsync<PanelUserResponse>($"{Routes.PanelUsers}/{id}");

    private async Task<PagedResponse<PanelUserResponse>> List(string query) =>
        (await Admin.GetAsync<PagedResponse<PanelUserResponse>>($"{Routes.PanelUsers}?{query}")).ShouldSucceed();

    private static UpdatePanelUserRequest UpdateOf(PanelUserResponse user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        NationalCode = user.NationalCode,
        MobileNumber = user.MobileNumber
    };

    /// <summary>Completes when the user's id comes on the channel other services listen on to drop cached access.</summary>
    private async Task<Task> AnnouncedAsync(Guid userId)
    {
        var announced = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var channel = RedisChannel.Literal("admin-panel:sessions:revoked");
        var subscriber = Factory.Services.GetRequiredService<IConnectionMultiplexer>().GetSubscriber();
        await subscriber.SubscribeAsync(channel, (_, message) =>
        {
            if (message == userId.ToString())
                announced.TrySetResult();
        });
        return announced.Task.ContinueWith(_ => subscriber.UnsubscribeAsync(channel)).Unwrap();
    }
}
