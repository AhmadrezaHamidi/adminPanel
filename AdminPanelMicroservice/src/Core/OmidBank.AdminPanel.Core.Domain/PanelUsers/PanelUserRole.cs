using OmidBank.AdminPanel.Core.Domain.Common;
using OmidBank.AdminPanel.Core.Domain.Roles;

namespace OmidBank.AdminPanel.Core.Domain.PanelUsers;

/// <summary>
/// Membership of a user in a role or a group. The kind is kept with the membership so that replacing the user's
/// roles (user form) leaves the groups alone, and the other way round. A membership may end at <see cref="ValidUntil"/>
/// (temporary access); after that it gives no access, but stays until it is removed or renewed.
/// </summary>
public class PanelUserRole
{
    public long Id { get; private set; }

    public Guid RoleId { get; private set; }

    public ERoleKind RoleKind { get; private set; }

    /// <summary>End of the membership (exclusive); <c>null</c> = no end.</summary>
    public DateTime? ValidUntil { get; private set; }

    public bool IsActiveAt(DateTime now) => ValidUntil is null || now < ValidUntil;

    private PanelUserRole()
    {
    }

    internal static PanelUserRole Join(Role role, DateTime now, DateTime? until = null) =>
        new() { RoleId = role.BusinessId, RoleKind = role.Kind, ValidUntil = Checked(now, until) };

    internal static PanelUserRole Reconstitute(long id, Guid roleId, ERoleKind roleKind, DateTime? validUntil = null) =>
        new() { Id = id, RoleId = BusinessIds.Require(roleId), RoleKind = roleKind, ValidUntil = validUntil };

    /// <summary>Renews (or ends) the membership; returns <c>false</c> when nothing changed.</summary>
    internal bool RenewUntil(DateTime now, DateTime? until)
    {
        if (ValidUntil == until)
            return false;

        ValidUntil = Checked(now, until);
        return true;
    }

    /// <summary>An end date must be after now (<see cref="ValidityPeriod"/> throws otherwise).</summary>
    private static DateTime? Checked(DateTime now, DateTime? until) => ValidityPeriod.Of(now, until).Until;
}
