using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;

namespace IdentityService.Application.Common;

/// <summary>
/// ورودی انتساب نقش فرم ← نقش‌ها و دامنهٔ کاربر، با سه قاعده:
///   ۱. دامنهٔ هر انتساب همان AllowedScopeType نقش است.
///   ۲. یک کاربر فقط یک دامنه دارد: همهٔ نقش‌ها یک نوع، شعبه = شعبهٔ خود کاربر، و یک شرکت.
///   ۳. ضد ارتقا: کاربر جاری همهٔ مجوزهای نقش را در همان دامنه دارد (برای نقش تازه یا دامنهٔ تازه)؛
///      با تغییر دامنه، دسترسی‌های جدای «اعطا»ی کاربر هم به دامنهٔ تازه می‌روند و همین بررسی را لازم دارند.
/// </summary>
public sealed class AssignmentResolver(IPanelRoleRepository roles)
{
    public sealed record Result(IReadOnlyList<RoleEntity> Roles, AccessScope? Scope, string? CompanyId, string? Error)
    {
        public static Result Fail(string error) => new([], null, null, error);
    }

    /// <param name="branchCode">کد شعبهٔ کاربر (بعد از ذخیرهٔ فرم).</param>
    /// <param name="current">نقش‌ها و دامنهٔ فعلی کاربر؛ برای کاربر تازه خالی.</param>
    /// <param name="allowOverrideKeys">کلیدهای دسترسی جدای «اعطا»ی کاربر</param>
    public async Task<Result> ResolveAsync(IReadOnlyList<RoleAssignmentInput> input, string? branchCode,
        EffectivePermissions actor, IReadOnlyCollection<int> currentRoleIds, AccessScope? currentScope, CancellationToken ct,
        IReadOnlyCollection<string>? allowOverrideKeys = null)
    {
        var ids = input.Select(a => a.RoleId).Distinct().ToList();
        if (ids.Count != input.Count)
            return Result.Fail("یک نقش دو بار انتخاب شده است.");

        var loaded = (await roles.GetByIdsAsync(ids, ct)).ToDictionary(r => r.Id);
        if (loaded.Count != ids.Count)
            return Result.Fail("بعضی از نقش‌های انتخاب‌شده وجود ندارند.");

        var selected = input.Select(a => loaded[a.RoleId]).ToList();
        foreach (var (item, role) in input.Zip(selected))
        {
            if (!role.IsActive)
                return Result.Fail($"نقش «{role.PersianTitle}» غیرفعال است.");
            if (item.Scope.ScopeType != role.AllowedScopeType)
                return Result.Fail($"نقش «{role.PersianTitle}» فقط با دامنهٔ {ScopeTitle(role.AllowedScopeType)} قابل انتساب است.");
        }

        var types = selected.Select(r => r.AllowedScopeType).Distinct().ToList();
        if (types.Count > 1)
            return Result.Fail("همهٔ نقش‌های یک کاربر باید یک نوع دامنه داشته باشند (سراسری، شعبه یا شرکت).");

        AccessScope? scope = null;
        string? companyId = null;
        switch (types.SingleOrDefault())
        {
            case AccessScopeType.Branch:
                var branch = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim();
                if (branch is null)
                    return Result.Fail("برای نقش شعبه، اول کد شعبهٔ کاربر را وارد کنید.");
                if (input.Any(a => !string.IsNullOrWhiteSpace(a.Scope.ScopeId) && a.Scope.ScopeId.Trim() != branch))
                    return Result.Fail($"دامنهٔ نقش شعبه همان شعبهٔ کاربر ({branch}) است.");
                scope = AccessScope.ForBranch(branch);
                break;

            case AccessScopeType.Company:
                var companies = input.Select(a => a.Scope.ScopeId?.Trim()).Distinct().ToList();
                if (companies.Count != 1 || string.IsNullOrEmpty(companies[0]))
                    return Result.Fail("برای نقش شرکت، یک شرکت انتخاب کنید (هر کاربر فقط یک شرکت دارد).");
                companyId = companies[0];
                scope = AccessScope.ForCompany(companyId!);
                break;

            default:
                if (selected.Count > 0) scope = AccessScope.Global;
                break;
        }

        foreach (var role in selected.Where(r => !currentRoleIds.Contains(r.Id) || scope != currentScope))
        {
            var keys = role.RolePanelMenus.Where(rm => rm.PanelMenu is { IsGrantable: true }).Select(rm => rm.PanelMenu.PermissionKey!);
            var denied = GrantGuard.FindUngrantable(actor, keys, scope!.Value);
            if (denied is not null)
                return Result.Fail($"شما مجوز «{denied}» را در دامنهٔ {scope} ندارید و نمی‌توانید نقش «{role.PersianTitle}» را بدهید.");
        }

        if (scope is { } newScope && newScope != currentScope && allowOverrideKeys is { Count: > 0 } &&
            GrantGuard.FindUngrantable(actor, allowOverrideKeys, newScope) is { } deniedOverride)
            return Result.Fail($"کاربر دسترسی جدای «{deniedOverride}» دارد که شما در دامنهٔ {newScope} ندارید؛ دامنه‌اش را نمی‌توانید عوض کنید.");

        return new Result(selected, scope, companyId, null);
    }

    private static string ScopeTitle(AccessScopeType type) => type switch
    {
        AccessScopeType.Branch => "شعبه",
        AccessScopeType.Company => "شرکت",
        _ => "سراسری",
    };
}
