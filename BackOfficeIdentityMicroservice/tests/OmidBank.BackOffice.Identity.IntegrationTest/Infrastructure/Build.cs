using OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Applications.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>Valid, unique request bodies; a test changes only what it is about with <c>with { ... }</c>.</summary>
public static class Build
{
    public static CreatePanelUserRequest PanelUser(params Guid[] roleIds) => new()
    {
        UserName = TestData.UserName(),
        FullName = "کاربر آزمون",
        NationalCode = TestData.NationalCode(),
        MobileNumber = TestData.Mobile(),
        RoleIds = roleIds,
        Password = TestData.TemporaryPassword
    };

    public static CreateRoleRequest Role(IReadOnlyList<Guid> permissionIds, params string[] userNames) => new()
    {
        Kind = ERoleKind.Role,
        PersianTitle = TestData.Title("نقش"),
        Scope = ERoleScope.Global,
        PermissionIds = permissionIds,
        UserNames = userNames
    };

    public static CreatePermissionRequest Permission() => new()
    {
        Key = $"test.key.{TestData.Next()}",
        Title = TestData.Title("دسترسی")
    };

    public static CreateApplicationRequest Application() => new()
    {
        ApplicationName = $"app-{TestData.Next()}",
        Title = TestData.Title("سامانه")
    };

    public static OpenAccessReviewRequest AccessReview() => new() { Title = TestData.Title("بازبینی"), DurationDays = 7 };
}
