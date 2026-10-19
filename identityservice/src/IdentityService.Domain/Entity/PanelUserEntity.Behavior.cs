using System.Linq;
using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

/// <summary>
/// رفتار دامنه‌ای کاربر پنل.
///
/// دامنهٔ داده روی خود کاربر است (هر کاربر فقط یک شعبه یا یک شرکت دارد):
///   نوع دامنه از AllowedScopeType نقش‌هایش می‌آید و همهٔ نقش‌های یک کاربر باید یک نوع داشته باشند؛
///   شناسهٔ دامنه BranchCode (برای نقش شعبه) یا CompanyId (برای نقش شرکت) خود کاربر است.
///
/// قواعدی که به داده‌های بیرون از این Aggregate نیاز دارند در Handler بررسی می‌شوند:
///   یکتایی UserName و UserCode، ضد ارتقا (GrantGuard)، حفاظت از آخرین ادمین.
/// </summary>
public partial class PanelUserEntity
{
    public static PanelUserEntity Create(int personId, string userName, string passwordHash,
        string fullName, string? userCode, string? email, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(passwordHash))
            throw new IdentityDomainException(IdentityDomainErrors.InvalidUserData, "نام کاربری و رمز الزامی است.");

        return new PanelUserEntity
        {
            PersonId = personId,
            UserName = userName.Trim().ToLowerInvariant(),
            PasswordHash = passwordHash,
            FullName = fullName.Trim(),
            UserCode = userCode?.Trim(),
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim(),
            IsActive = true,
            CreationTime = now,
        };
    }

    public void UpdateProfile(string fullName, string? userCode, string? email)
    {
        FullName = fullName.Trim();
        UserCode = userCode?.Trim();
        Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
    }

    /// <summary>
    /// شعبهٔ کاربر. برای کاربری که نقش شعبه دارد، تغییر آن یعنی تغییر دامنهٔ داده؛
    /// پس کد شعبه را نمی‌شود خالی کرد.
    /// </summary>
    public void SetBranch(string? branchCode, string? branchName)
    {
        var code = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim();
        if (code is null && ActiveRoles().Any(r => r.AllowedScopeType == AccessScopeType.Branch))
            throw new IdentityDomainException(IdentityDomainErrors.ScopeMissing, "کاربر نقش شعبه دارد؛ کد شعبه الزامی است.");

        BranchCode = code;
        BranchName = string.IsNullOrWhiteSpace(branchName) ? null : branchName.Trim();
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void ChangePasswordHash(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new IdentityDomainException(IdentityDomainErrors.InvalidUserData, "رمز جدید الزامی است.");
        PasswordHash = newPasswordHash;
    }

    // ── نقش و دامنه ────────────────────────────────────────────

    /// <summary>
    /// جایگزینی کامل نقش‌ها. نقش‌ها باید بارگذاری شده باشند.
    /// companyId فقط برای نقش‌های دامنهٔ شرکت لازم است و روی کاربر ذخیره می‌شود.
    /// </summary>
    /// <returns>true اگر نقش یا شرکت کاربر عوض شد.</returns>
    public bool ReplaceRoles(IReadOnlyCollection<RoleEntity> roles, string? companyId)
    {
        foreach (var role in roles)
            role.EnsureAssignable();

        var scopeType = SingleScopeType(roles);
        var company = string.IsNullOrWhiteSpace(companyId) ? null : companyId.Trim();
        if (scopeType == AccessScopeType.Branch && BranchCode is null)
            throw new IdentityDomainException(IdentityDomainErrors.ScopeMissing, "برای نقش شعبه، اول کد شعبهٔ کاربر را وارد کنید.");
        if (scopeType == AccessScopeType.Company && company is null)
            throw new IdentityDomainException(IdentityDomainErrors.ScopeMissing, "برای نقش شرکت، شرکت را انتخاب کنید.");

        var newCompany = scopeType == AccessScopeType.Company ? company : null;
        var target = roles.Select(r => r.Id).ToHashSet();
        var current = PanelUserRoles.Select(r => r.RoleId).ToHashSet();
        if (target.SetEquals(current) && newCompany == CompanyId)
            return false;

        foreach (var assignment in PanelUserRoles.Where(a => !target.Contains(a.RoleId)).ToList())
            PanelUserRoles.Remove(assignment);
        foreach (var role in roles.Where(r => !current.Contains(r.Id)))
            PanelUserRoles.Add(new PanelUserRoleEntity { RoleId = role.Id, Role = role });

        CompanyId = newCompany;
        return true;
    }

    /// <summary>
    /// دامنهٔ دادهٔ کاربر؛ null یعنی کاربر نقش فعالی ندارد (و هیچ مجوزی ندارد).
    /// اگر داده خراب باشد (نقش‌هایی با دامنهٔ متفاوت، یا شعبه/شرکت خالی) خطا می‌دهد.
    /// </summary>
    public AccessScope? DataScope()
    {
        var roles = ActiveRoles().ToList();
        if (roles.Count == 0)
            return null;

        return SingleScopeType(roles) switch
        {
            AccessScopeType.Global => AccessScope.Global,
            AccessScopeType.Branch => AccessScope.ForBranch(BranchCode!),
            _ => AccessScope.ForCompany(CompanyId!),
        };
    }

    // ── دسترسی جدا برای همین کاربر ──────────────────────────────

    /// <returns>true اگر چیزی عوض شد.</returns>
    public bool SetMenuOverride(PanelMenuEntity menu, PermissionEffect effect, int actorId, DateTime now)
    {
        menu.EnsureGrantable();
        var existing = PanelUserMenus.FirstOrDefault(p => p.PanelMenuId == menu.Id);
        if (existing is not null)
        {
            if (existing.Effect == effect) return false;
            existing.Effect = effect;
            return true;
        }

        PanelUserMenus.Add(new PanelUserMenuEntity
        {
            PanelMenuId = menu.Id,
            PanelMenu = menu,
            Effect = effect,
            CreatedAt = now,
            CreatedByPanelUserId = actorId,
        });
        return true;
    }

    /// <returns>true اگر چیزی حذف شد.</returns>
    public bool RemoveMenuOverride(int panelMenuId)
    {
        var existing = PanelUserMenus.FirstOrDefault(p => p.PanelMenuId == panelMenuId);
        if (existing is null) return false;
        PanelUserMenus.Remove(existing);
        return true;
    }

    private IEnumerable<RoleEntity> ActiveRoles() =>
        PanelUserRoles.Select(a => a.Role).Where(r => r is { IsActive: true });

    private static AccessScopeType SingleScopeType(IEnumerable<RoleEntity> roles)
    {
        var types = roles.Select(r => r.AllowedScopeType).Distinct().ToList();
        if (types.Count > 1)
            throw new IdentityDomainException(IdentityDomainErrors.MixedScopes,
                "همهٔ نقش‌های یک کاربر باید یک نوع دامنه داشته باشند (سراسری، شعبه یا شرکت).");
        return types.Count == 0 ? AccessScopeType.Global : types[0];
    }
}
