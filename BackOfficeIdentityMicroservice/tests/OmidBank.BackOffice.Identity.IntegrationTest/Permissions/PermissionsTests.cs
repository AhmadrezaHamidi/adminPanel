using System.Net;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Permissions;

/// <summary>Every permission command and query: create, update, activate, get, list.</summary>
public class PermissionsTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Create_registers_a_menu_item_under_its_parent()
    {
        var parent = await CreatedAsync(Build.Permission());
        var request = Build.Permission() with { ParentId = parent.Id, Url = "/users", IconName = "users", EnTitle = "Users" };

        var permission = (await Create(request)).ShouldSucceed();

        permission.Should().BeEquivalentTo(new
        {
            request.Key, request.Title, request.EnTitle, request.Url, request.IconName, request.ParentId,
            Status = EPermissionStatus.Active
        });
        (await Get(permission.Id)).ShouldSucceed().Should().BeEquivalentTo(permission);
    }

    [Fact]
    public async Task Create_refuses_a_duplicate_title_or_key()
    {
        var existing = await CreatedAsync(Build.Permission());

        (await Create(Build.Permission() with { Title = existing.Title }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PermissionDuplicated);
        (await Create(Build.Permission() with { Key = existing.Key }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PermissionDuplicated);
    }

    [Fact]
    public async Task Create_refuses_an_invalid_key_an_empty_title_and_an_unknown_parent()
    {
        (await Create(Build.Permission() with { Key = "bad key!" })).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await Create(Build.Permission() with { Title = "" })).ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await Create(Build.Permission() with { ParentId = Guid.NewGuid() }))
            .ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PermissionNotFound);
    }

    [Fact]
    public async Task Update_changes_the_fields()
    {
        var permission = await CreatedAsync(Build.Permission());
        var request = UpdateOf(permission) with { Title = TestData.Title("عنوان تازه"), Key = $"test.renamed.{TestData.Next()}" };

        (await Update(request)).ShouldSucceed().Should().BeEquivalentTo(new { request.Title, request.Key });
    }

    [Fact]
    public async Task Update_refuses_itself_or_a_child_as_the_parent()
    {
        var parent = await CreatedAsync(Build.Permission());
        var child = await CreatedAsync(Build.Permission() with { ParentId = parent.Id });

        (await Update(UpdateOf(parent) with { ParentId = parent.Id }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
        (await Update(UpdateOf(parent) with { ParentId = child.Id }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.RequestInvalid);
    }

    [Fact]
    public async Task Update_refuses_a_taken_title_and_an_unknown_permission()
    {
        var permission = await CreatedAsync(Build.Permission());
        var other = await CreatedAsync(Build.Permission());

        (await Update(UpdateOf(permission) with { Title = other.Title }))
            .ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.PermissionDuplicated);
        (await Update(UpdateOf(permission) with { Id = Guid.NewGuid() }))
            .ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PermissionNotFound);
    }

    [Fact]
    public async Task Set_active_switches_the_status_and_ignores_the_same_status()
    {
        var permission = await CreatedAsync(Build.Permission());

        (await SetActive(permission.Id, false)).ShouldSucceed().Status.Should().Be(EPermissionStatus.Inactive);
        (await SetActive(permission.Id, false)).ShouldSucceed().Status.Should().Be(EPermissionStatus.Inactive);
        (await SetActive(permission.Id, true)).ShouldSucceed().Status.Should().Be(EPermissionStatus.Active);
        (await SetActive(Guid.NewGuid(), true)).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PermissionNotFound);
    }

    [Fact]
    public async Task Get_and_list_find_the_permission()
    {
        var permission = await CreatedAsync(Build.Permission());

        (await Admin.GetAsync<PagedResponse<PermissionResponse>>($"{Routes.Permissions}?term={permission.Key}"))
            .ShouldSucceed().Items.Should().ContainSingle().Which.Id.Should().Be(permission.Id);
        (await Get(Guid.NewGuid())).ShouldFail(HttpStatusCode.NotFound, BackOfficeIdentityErrorCodes.PermissionNotFound);
    }

    private async Task<PermissionResponse> CreatedAsync(CreatePermissionRequest request) => (await Create(request)).ShouldSucceed();

    private Task<ApiResponse<PermissionResponse>> Create(CreatePermissionRequest request) =>
        Admin.PostAsync<PermissionResponse>(Routes.Permissions, request);

    private Task<ApiResponse<PermissionResponse>> Update(UpdatePermissionRequest request) =>
        Admin.PutAsync<PermissionResponse>($"{Routes.Permissions}/{request.Id}", request);

    private Task<ApiResponse<PermissionResponse>> SetActive(Guid id, bool active) =>
        Admin.PostAsync<PermissionResponse>($"{Routes.Permissions}/{id}/{(active ? "activate" : "deactivate")}");

    private Task<ApiResponse<PermissionResponse>> Get(Guid id) => Admin.GetAsync<PermissionResponse>($"{Routes.Permissions}/{id}");

    private static UpdatePermissionRequest UpdateOf(PermissionResponse permission) => new()
    {
        Id = permission.Id,
        Key = permission.Key,
        Title = permission.Title,
        ParentId = permission.ParentId
    };
}
