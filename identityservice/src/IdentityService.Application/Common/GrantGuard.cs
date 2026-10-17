using IdentityService.Domain.Authorization;

namespace IdentityService.Application.Common;

/// <summary>
/// ضد ارتقای دسترسی: هیچ‌کس نمی‌تواند مجوزی را در دامنه‌ای بدهد که خودش در همان دامنه ندارد.
/// </summary>
public static class GrantGuard
{
    /// <summary>اولین کلیدی که کاربر جاری اجازهٔ اعطایش در این دامنه را ندارد؛ null یعنی همه مجاز است.</summary>
    public static string? FindUngrantable(EffectivePermissions actor, IEnumerable<string> keys, AccessScope scope)
    {
        var resource = ToResource(scope);
        return keys.FirstOrDefault(key => !actor.Can(key, resource));
    }

    /// <summary>
    /// اولین مجوز (کلید و دامنه) که کاربر هدف دارد ولی کاربر جاری ندارد؛ null یعنی هدف از کاربر جاری قوی‌تر نیست.
    /// برای عملیاتی مثل Reset رمز که عملاً کنترل حساب هدف را به کاربر جاری می‌دهد.
    /// </summary>
    public static string? FindUncoveredGrant(EffectivePermissions actor, EffectivePermissions target) =>
        target.ToSnapshot().Grants
            .Where(g => g.Effect == Domain.Entity.PermissionEffect.Allow)
            .Select(g => (g.Key, Scope: AccessScope.From(g.ScopeType, g.ScopeId)))
            .Where(g => !actor.Can(g.Key, ToResource(g.Scope)))
            .Select(g => $"{g.Key} ({g.Scope})")
            .FirstOrDefault();

    /// <summary>
    /// دامنهٔ انتساب به‌صورت منبع: سراسری فقط با مجوز سراسری پوشش داده می‌شود؛
    /// شعبه با همان شعبه یا سراسری؛ شرکت با همان شرکت یا سراسری.
    /// </summary>
    public static ResourceScope ToResource(AccessScope scope) => scope.Type switch
    {
        AccessScopeType.Branch => new ResourceScope(scope.Id, null),
        AccessScopeType.Company => new ResourceScope(null, scope.Id),
        _ => ResourceScope.None,
    };
}
