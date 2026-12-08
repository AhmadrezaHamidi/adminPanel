using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Common;

/// <summary>
/// QA F-01..F-04: the permission keys of the signed-in admin, of a target user and of roles, for
/// <see cref="DomainService.Policies.AccessAuthorityPolicy"/>. A key counts like in panel access: an active permission
/// of an active role through a membership that has not expired.
/// </summary>
public sealed class AccessAuthority(
    IRequestContext requestContext,
    IPanelUsersCommandRepository users,
    IRolesCommandRepository roles,
    IPermissionsQueryRepository permissionsQuery)
{
    /// <summary>The signed-in admin, or <c>null</c> when nobody is signed in or the account is gone or inactive.</summary>
    public async Task<AccessActor?> ActorAsync(DateTime now, CancellationToken ct)
    {
        if (requestContext.CurrentUserId is not { } id)
            return null;

        var actor = await users.RetrieveAsync(id, ct);
        if (actor is null || !actor.IsActive)
            return null;

        return new AccessActor(actor.BusinessId, await KeysOfAsync(actor, now, ct));
    }

    public async Task<IReadOnlySet<string>> KeysOfAsync(PanelUser user, DateTime now, CancellationToken ct) =>
        await KeysOfRolesAsync(await roles.RetrieveManyAsync(user.ActiveRoleIdsAt(now), ct), ct);

    public async Task<IReadOnlySet<string>> KeysOfRolesAsync(IEnumerable<Role> granted, CancellationToken ct)
    {
        var ids = granted.Where(role => role.IsActive).Select(role => role.BusinessId).ToList();
        if (ids.Count == 0)
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        return (await permissionsQuery.ActiveKeysAsync(ids, ct)).Select(key => key.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
