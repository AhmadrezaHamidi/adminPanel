using System.Linq;
using IdentityService.Domain.Entity;

namespace IdentityService.Domain.Authorization;

/// <summary>
/// مجوز مؤثر یک کاربر پنل:
///   کلیدها = ⋃ RolePanelMenu نقش‌های فعال ∪ PanelUserMenu(Allow) − PanelUserMenu(Deny)
///            (فقط ردیف‌های فعال PanelMenu که PermissionKey دارند)
///   دامنه  = یک دامنه برای همهٔ کلیدها: AllowedScopeType نقش‌ها با شعبه یا شرکت خود کاربر
/// کاربر غیرفعال، کاربر بدون نقش فعال و دادهٔ ناسازگار ← هیچ مجوزی (بسته).
/// </summary>
public sealed class EffectivePermissions
{
    private readonly HashSet<string> _keys;

    private EffectivePermissions(HashSet<string> keys, AccessScope? scope)
    {
        _keys = keys;
        Scope = scope;
    }

    public static EffectivePermissions None { get; } = new([], null);

    /// <summary>دامنهٔ دادهٔ کاربر؛ null یعنی هیچ مجوزی ندارد.</summary>
    public AccessScope? Scope { get; }

    public IReadOnlyCollection<string> Keys => _keys;

    /// <summary>PanelUserRoles ← Role ← RolePanelMenus ← PanelMenu و PanelUserMenus ← PanelMenu باید بارگذاری شده باشند.</summary>
    public static EffectivePermissions Build(PanelUserEntity user) => Build(user, asIfActive: false, withoutRoleId: null);

    /// <summary>
    /// مجوزی که کاربر با فعال‌شدن دارد. برای ضد ارتقا روی کاربر غیرفعال: کسی که از او ضعیف‌تر است
    /// نباید با ویرایش یا فعال‌کردنش کنترل حسابی قوی‌تر از خودش را بگیرد.
    /// </summary>
    public static EffectivePermissions Potential(PanelUserEntity user) => Build(user, asIfActive: true, withoutRoleId: null);

    /// <param name="asIfActive">وضعیت غیرفعال کاربر نادیده گرفته شود</param>
    /// <param name="withoutRoleId">«اگر این نقش چیزی ندهد» (غیرفعال‌شدن نقش یا برداشتن مجوز از آن، برای حفاظت آخرین ادمین)</param>
    public static EffectivePermissions Build(PanelUserEntity user, bool asIfActive, int? withoutRoleId)
    {
        if (!user.IsActive && !asIfActive)
            return None;

        AccessScope? scope;
        try
        {
            scope = user.DataScope();
        }
        catch (IdentityDomainException)
        {
            return None;
        }
        if (scope is null)
            return None;

        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var assignment in user.PanelUserRoles.Where(a => a.Role is { IsActive: true } && a.RoleId != withoutRoleId))
            foreach (var rm in assignment.Role.RolePanelMenus.Where(rm => rm.PanelMenu is { IsGrantable: true }))
                keys.Add(rm.PanelMenu.PermissionKey!);

        foreach (var o in user.PanelUserMenus.Where(o => o.Effect == PermissionEffect.Allow && o.PanelMenu is { IsGrantable: true }))
            keys.Add(o.PanelMenu.PermissionKey!);
        foreach (var o in user.PanelUserMenus.Where(o => o.Effect == PermissionEffect.Deny && o.PanelMenu?.PermissionKey is not null))
            keys.Remove(o.PanelMenu.PermissionKey!);

        return new EffectivePermissions(keys, scope);
    }

    /// <summary>این کلید را روی این منبع دارد؟</summary>
    public bool Can(string key, ResourceScope resource) =>
        Scope is not null && _keys.Contains(key) && Scope.Value.Covers(resource);

    /// <summary>این کلید را در دامنهٔ خودش دارد؟ (چک اولیهٔ endpoint)</summary>
    public bool HasAnywhere(string key) => Scope is not null && _keys.Contains(key);

    /// <summary>به شکل grant با دامنه، برای Facility (Resolve) و فرانت (Me).</summary>
    public IReadOnlyList<GrantSnapshot> Grants =>
        Scope is null
            ? []
            : _keys.OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
                .Select(k => new GrantSnapshot(k, Scope.Value.Type, Scope.Value.Id, PermissionEffect.Allow))
                .ToList();
}

public sealed record GrantSnapshot(string Key, AccessScopeType ScopeType, string? ScopeId, PermissionEffect Effect);
