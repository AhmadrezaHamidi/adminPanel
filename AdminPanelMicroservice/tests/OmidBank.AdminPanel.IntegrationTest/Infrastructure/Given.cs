using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelUsers.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Roles.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Roles.Response;

namespace OmidBank.AdminPanel.IntegrationTest.Infrastructure;

/// <summary>Arrange steps through the API as the admin, so every test starts from data the real flows made.</summary>
public sealed class Given(AdminPanelApiFactory factory, Authenticator auth)
{
    private ApiClient Admin => factory.Admin;

    public async Task<Guid> PermissionIdAsync(string key)
    {
        var page = (await Admin.GetAsync<PagedResponse<PermissionResponse>>($"{Routes.Permissions}?term={key}&pageSize=200"))
            .ShouldSucceed();
        return page.Items.Single(permission => permission.Key == key).Id;
    }

    public async Task<RoleDetailResponse> RoleAsync(params string[] keys) => await RoleAsync(Build.Role(await PermissionIdsAsync(keys)));

    public async Task<RoleDetailResponse> RoleAsync(CreateRoleRequest request) =>
        (await Admin.PostAsync<RoleDetailResponse>(Routes.Roles, request)).ShouldSucceed();

    public async Task<PanelUserResponse> UserAsync(params string[] keys) =>
        await UserAsync(Build.PanelUser((await RoleAsync(keys)).Id));

    public async Task<PanelUserResponse> UserAsync(CreatePanelUserRequest request) =>
        (await Admin.PostAsync<PanelUserResponse>(Routes.PanelUsers, request)).ShouldSucceed();

    /// <summary>A new user with a role that grants <paramref name="keys"/>, signed in (temporary password replaced).</summary>
    public async Task<(PanelUserResponse User, ApiClient Client)> SignedInUserAsync(params string[] keys)
    {
        var user = await UserAsync(keys);
        return (user, await auth.SignInFirstTimeAsync(user.UserName, TestData.TemporaryPassword));
    }

    private async Task<Guid[]> PermissionIdsAsync(string[] keys) =>
        await Task.WhenAll(keys.Select(PermissionIdAsync));
}
