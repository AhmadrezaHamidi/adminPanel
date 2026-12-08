using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.DomainService.Policies;

/// <summary>
/// گزارش QA (F-01..F-04): هیچ ادمینی دسترسی مدیریتی پنل (کلیدهای <see cref="AdminKeyPrefix"/>*) بیش از آنچه خودش
/// دارد نمی‌دهد، و حساب کسی را که کلید مدیریتی‌ای دارد که او ندارد تغییر نمی‌دهد. پس سوپرادمین (کسی که همه کلیدهای
/// مدیریتی را دارد) فقط به دست سوپرادمین دیگر ساخته، ویرایش، ریست، غیرفعال یا بیرون انداخته می‌شود؛ بدون اینکه نام
/// نقش «سوپرادمین» جایی در کد ثابت شده باشد. کلیدهای سرویس‌های دیگر (facility.*، sample.* و ...) آزادانه داده می‌شوند.
/// </summary>
public static class AccessAuthorityPolicy
{
    /// <summary>Keys of this panel itself (users, roles, permissions, ...): the ones that can hand out more access.</summary>
    public const string AdminKeyPrefix = "admin.";

    /// <summary>
    /// The keys that let someone rebuild every other access (users and roles). At least one active user must keep both
    /// (QA F-03: an access review never removes the last of them).
    /// </summary>
    public static readonly IReadOnlyList<string> AccessAdminKeys = ["admin.users.write", "admin.roles.write"];

    public static bool IsAdminKey(string? key) =>
        key is not null && key.StartsWith(AdminKeyPrefix, StringComparison.OrdinalIgnoreCase);

    /// <summary>Every admin key in <paramref name="grantedKeys"/> must be one the actor holds.</summary>
    public static void EnsureMayGrant(IReadOnlySet<string> actorKeys, IEnumerable<string?> grantedKeys)
    {
        ArgumentNullException.ThrowIfNull(actorKeys);
        ArgumentNullException.ThrowIfNull(grantedKeys);
        if (grantedKeys.Any(key => IsAdminKey(key) && !actorKeys.Contains(key!)))
            throw new AccessGrantBeyondOwnException();
    }

    /// <summary>ادمین فقط حساب کسی را تغییر می‌دهد که همهٔ کلیدهای مدیریتی‌اش را خودش هم دارد.</summary>
    public static void EnsureMayManage(IReadOnlySet<string> actorKeys, IEnumerable<string> targetKeys)
    {
        ArgumentNullException.ThrowIfNull(actorKeys);
        ArgumentNullException.ThrowIfNull(targetKeys);
        if (targetKeys.Any(key => IsAdminKey(key) && !actorKeys.Contains(key)))
            throw new PanelUserOutranksActorException();
    }

    /// <summary>غیرفعال کردن، تغییر نقش یا ریست رمزِ حساب خود از مسیر ادمین ممنوع است (قفل شدن پنل، ارتقای خودسرانه).</summary>
    public static void EnsureNotSelf(Guid actorId, Guid targetId)
    {
        if (actorId == targetId)
            throw new PanelUserSelfChangeException();
    }
}
