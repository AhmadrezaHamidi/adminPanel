using IdentityService.Domain.Entity;

namespace IdentityService.Domain.Authorization;

/// <summary>
/// مجوزهای مؤثر یک کاربر به‌صورت (کلید ← دامنه‌ها).
/// قاعده: مجوز روی منبع داده می‌شود اگر یک Allow (از نقش یا override) آن را پوشش دهد
/// و هیچ Deny آن را پوشش ندهد. «گسترده‌ترین دامنه» وجود ندارد؛ هر مجوز با دامنهٔ خودش سنجیده می‌شود.
/// </summary>
public sealed class EffectivePermissions
{
    private readonly Dictionary<string, List<AccessScope>> _allows;
    private readonly Dictionary<string, List<AccessScope>> _denies;

    public int PermissionVersion { get; }

    private EffectivePermissions(Dictionary<string, List<AccessScope>> allows,
        Dictionary<string, List<AccessScope>> denies, int permissionVersion)
    {
        _allows = allows;
        _denies = denies;
        PermissionVersion = permissionVersion;
    }

    /// <summary>
    /// پیش‌نیاز بارگذاری: PanelUserRoles.Role.RolePermissions.Permission و PanelUserPermissions.Permission.
    /// </summary>
    public static EffectivePermissions Build(PanelUserEntity user)
    {
        var allows = new Dictionary<string, List<AccessScope>>(StringComparer.OrdinalIgnoreCase);
        var denies = new Dictionary<string, List<AccessScope>>(StringComparer.OrdinalIgnoreCase);

        if (!user.IsActive)
            return new EffectivePermissions(allows, denies, user.PermissionVersion);

        foreach (var assignment in user.PanelUserRoles.Where(a => a.Role.IsActive))
            foreach (var rp in assignment.Role.RolePermissions.Where(rp => rp.Permission.IsActive))
                Add(allows, rp.Permission.Key, assignment.Scope);

        foreach (var ov in user.PanelUserPermissions.Where(o => o.Permission.IsActive))
            Add(ov.Effect == PermissionEffect.Deny ? denies : allows, ov.Permission.Key, ov.Scope);

        return new EffectivePermissions(allows, denies, user.PermissionVersion);
    }

    /// <summary>بازسازی از snapshot ذخیره‌شده در session (Redis).</summary>
    public static EffectivePermissions FromSnapshot(EffectivePermissionsSnapshot snapshot)
    {
        var allows = new Dictionary<string, List<AccessScope>>(StringComparer.OrdinalIgnoreCase);
        var denies = new Dictionary<string, List<AccessScope>>(StringComparer.OrdinalIgnoreCase);
        foreach (var g in snapshot.Grants)
            Add(g.Effect == PermissionEffect.Deny ? denies : allows, g.Key, AccessScope.From(g.ScopeType, g.ScopeId));
        return new EffectivePermissions(allows, denies, snapshot.PermissionVersion);
    }

    /// <summary>چک کامل روی منبع هدف (در Handler).</summary>
    public bool Can(string key, ResourceScope resource) =>
        _allows.TryGetValue(key, out var allowed) && allowed.Any(s => s.Covers(resource)) &&
        !(_denies.TryGetValue(key, out var denied) && denied.Any(s => s.Covers(resource)));

    /// <summary>
    /// چک اولیه در Attribute: کاربر این مجوز را در حداقل یک دامنه دارد؟
    /// (چک واقعی روی منبع بعداً با <see cref="Can"/> انجام می‌شود.)
    /// </summary>
    public bool HasAnywhere(string key) =>
        _allows.TryGetValue(key, out var allowed) && allowed.Count > 0 &&
        !(_denies.TryGetValue(key, out var denied) && denied.Contains(AccessScope.Global));

    /// <summary>دامنه‌های مجاز یک مجوز، برای فیلتر کردن Query قبل از صفحه‌بندی.</summary>
    public IReadOnlyList<AccessScope> ScopesFor(string key) =>
        _allows.TryGetValue(key, out var allowed) ? allowed : [];

    /// <summary>
    /// برای فرانت (Me): دامنه‌های Allow هر کلید منهای Denyهای هم‌دامنه؛ Deny سراسری کل کلید را برمی‌دارد (مثل <see cref="HasAnywhere"/>).
    /// کلیدی که دامنه‌ای برایش نماند برنمی‌گردد تا دکمه‌ای که سرور رد می‌کند نمایش داده نشود.
    /// Deny روی شعبه برای Allow سراسری فقط سمت سرور (<see cref="Can"/>) اعمال می‌شود؛ کلید برای بقیهٔ شعب می‌ماند.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<AccessScope>> ForClient()
    {
        var result = new Dictionary<string, IReadOnlyList<AccessScope>>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, allowed) in _allows)
        {
            var denied = _denies.TryGetValue(key, out var d) ? d : [];
            if (denied.Contains(AccessScope.Global))
                continue;
            var scopes = allowed.Where(s => !denied.Contains(s)).ToList();
            if (scopes.Count > 0)
                result[key] = scopes;
        }
        return result;
    }

    public EffectivePermissionsSnapshot ToSnapshot() => new(
        PermissionVersion,
        _allows.SelectMany(kv => kv.Value.Select(s => new GrantSnapshot(kv.Key, s.Type, s.Id, PermissionEffect.Allow)))
            .Concat(_denies.SelectMany(kv => kv.Value.Select(s => new GrantSnapshot(kv.Key, s.Type, s.Id, PermissionEffect.Deny))))
            .ToList());

    private static void Add(Dictionary<string, List<AccessScope>> map, string key, AccessScope scope)
    {
        if (!map.TryGetValue(key, out var list))
            map[key] = list = [];
        if (!list.Contains(scope))
            list.Add(scope);
    }
}

public sealed record EffectivePermissionsSnapshot(int PermissionVersion, IReadOnlyList<GrantSnapshot> Grants);

public sealed record GrantSnapshot(string Key, AccessScopeType ScopeType, string? ScopeId, PermissionEffect Effect);
