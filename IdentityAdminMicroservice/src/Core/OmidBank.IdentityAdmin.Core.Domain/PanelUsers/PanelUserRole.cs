using OmidBank.IdentityAdmin.Core.Domain.Roles;

namespace OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

/// <summary>
/// Membership of a user in a role or a group. The kind is kept with the membership so that replacing the user's
/// roles (user form) leaves the groups alone, and the other way round.
/// </summary>
public class PanelUserRole
{
    public long Id { get; private set; }

    public Guid RoleId { get; private set; }

    public ERoleKind RoleKind { get; private set; }

    private PanelUserRole()
    {
    }

    internal static PanelUserRole Join(Role role) =>
        new() { RoleId = role.BusinessId, RoleKind = role.Kind };

    public static PanelUserRole Reconstitute(long id, Guid roleId, ERoleKind roleKind) =>
        new() { Id = id, RoleId = BusinessIds.Require(roleId), RoleKind = roleKind };
}
