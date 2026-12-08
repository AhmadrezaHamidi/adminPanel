namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

/// <summary>The permission keys this service checks. Each must exist as an active Permission granted to a role.</summary>
public static class PanelPermissionKeys
{
    public const string UsersRead = "admin.users.read";
    public const string UsersWrite = "admin.users.write";
    public const string RolesRead = "admin.roles.read";
    public const string RolesWrite = "admin.roles.write";
    public const string PermissionsRead = "admin.permissions.read";
    public const string PermissionsWrite = "admin.permissions.write";
    public const string SecurityEventsRead = "admin.security-events.read";
    public const string AccessReviewsRead = "admin.access-reviews.read";
    public const string AccessReviewsDecide = "admin.access-reviews.decide";
    public const string ApplicationsRead = "admin.applications.read";
    public const string ApplicationsWrite = "admin.applications.write";
    public const string BranchesRead = "admin.branches.read";
    public const string BranchesWrite = "admin.branches.write";

    public static readonly IReadOnlyList<string> All =
        [UsersRead, UsersWrite, RolesRead, RolesWrite, PermissionsRead, PermissionsWrite, SecurityEventsRead,
         AccessReviewsRead, AccessReviewsDecide,
         ApplicationsRead, ApplicationsWrite, BranchesRead, BranchesWrite];
}
