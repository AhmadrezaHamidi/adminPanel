using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

/// <summary>
/// عضویت کاربر در یک نقش یا گروه (Entity داخل Aggregate کاربر).
/// نوع (نقش/گروه) کنار عضویت نگه داشته می‌شود تا جایگزینی نقش‌ها در فرم کاربر به گروه‌ها دست نزند و برعکس.
/// عضویت می‌تواند در <see cref="ValidUntil"/> تمام شود (دسترسی موقت)؛ بعد از آن دسترسی نمی‌دهد ولی تا حذف یا تمدید می‌ماند.
/// </summary>
public class PanelUserRole
{
    public long Id { get; private set; }

    /// <summary>BusinessId نقش یا گروه.</summary>
    public Guid RoleId { get; private set; }

    /// <summary>نوع نقش در لحظه عضویت (نوع نقش بعداً عوض نمی‌شود).</summary>
    public ERoleKind RoleKind { get; private set; }

    /// <summary>End of the membership (exclusive); <c>null</c> = no end.</summary>
    public DateTime? ValidUntil { get; private set; }

    public bool IsActiveAt(DateTime now) => ValidUntil is null || now < ValidUntil;

    private PanelUserRole()
    {
    }

    /// <summary>فقط از داخل <see cref="PanelUser"/> ساخته می‌شود.</summary>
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
