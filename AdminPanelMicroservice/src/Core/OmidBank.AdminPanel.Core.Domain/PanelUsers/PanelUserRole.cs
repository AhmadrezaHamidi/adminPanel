using OmidBank.AdminPanel.Core.Domain.Roles;

namespace OmidBank.AdminPanel.Core.Domain.PanelUsers;

/// <summary>
/// عضویت کاربر در یک نقش یا گروه (Entity داخل Aggregate کاربر).
/// نوع (نقش/گروه) کنار عضویت نگه داشته می‌شود تا جایگزینی نقش‌ها در فرم کاربر به گروه‌ها دست نزند و برعکس.
/// </summary>
public class PanelUserRole
{
    public long Id { get; private set; }

    /// <summary>BusinessId نقش یا گروه.</summary>
    public Guid RoleId { get; private set; }

    /// <summary>نوع نقش در لحظه عضویت (نوع نقش بعداً عوض نمی‌شود).</summary>
    public ERoleKind RoleKind { get; private set; }

    private PanelUserRole()
    {
    }

    /// <summary>فقط از داخل <see cref="PanelUser"/> ساخته می‌شود.</summary>
    internal static PanelUserRole Join(Role role) =>
        new() { RoleId = role.BusinessId, RoleKind = role.Kind };

    internal static PanelUserRole Reconstitute(long id, Guid roleId, ERoleKind roleKind) =>
        new() { Id = id, RoleId = BusinessIds.Require(roleId), RoleKind = roleKind };
}
