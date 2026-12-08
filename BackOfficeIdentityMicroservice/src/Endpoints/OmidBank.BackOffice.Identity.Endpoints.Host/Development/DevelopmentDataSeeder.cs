using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

namespace OmidBank.BackOffice.Identity.Endpoints.Host.Development;

/// <summary>
/// The first admin for a local run: this service's permission keys, a global «مدیر سیستم» role that grants them, and
/// one user with a temporary password. Everything goes through the aggregates. Runs once: nothing happens when the
/// admin user name already exists.
/// </summary>
public sealed class DevelopmentDataSeeder(
    IPermissionsCommandRepository permissions,
    IRolesCommandRepository roles,
    IPanelUsersCommandRepository users,
    IPasswordHasher hasher,
    IUnitOfWork unitOfWork,
    IOptions<DevelopmentOptions> options,
    ILogger<DevelopmentDataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken ct)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.AdminPassword))
        {
            logger.LogWarning("Development:AdminPassword is empty; no admin is seeded");
            return;
        }

        if (await users.UserNameExistsAsync(UserName.Normalize(settings.AdminUserName), ct: ct))
            return;

        var now = DateTime.Now;
        var granted = new List<Permission>();
        foreach (var key in PanelPermissionKeys.All)
        {
            var permission = Permission.Register(key, key, key, null, null, null, null, isInternal: true, isActive: true, now);
            await permissions.InsertAsync(permission, ct);
            granted.Add(permission);
        }

        await unitOfWork.SaveChangesAsync(ct);

        var role = Role.Register(ERoleKind.Role, "مدیر سیستم", "System admin", null, ERoleScope.Global, true, null, now);
        role.GrantPermissions(granted, now);
        await roles.InsertAsync(role, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var admin = PanelUser.Register(
            UserName.Of(settings.AdminUserName),
            NationalCode.Of(settings.AdminNationalCode),
            Msisdn.Of(settings.AdminMobile),
            new PanelUserDetails("مدیر سیستم", null, null, null, null),
            PlainPassword.Of(settings.AdminPassword),
            hasher,
            now);
        admin.AssignRoles([role], null, now);
        await users.InsertAsync(admin, ct);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Seeded admin {UserName} with {Count} permissions", settings.AdminUserName, granted.Count);
    }
}
