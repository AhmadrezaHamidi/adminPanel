using IdentityService.Domain.Authorization;

namespace IdentityService.Domain.Entity;

/// <summary>
/// رفتار دامنه‌ای کاربر پنل. هر متدی که دسترسی مؤثر را عوض کند، PermissionVersion را بالا می‌برد
/// تا نشست‌های قبلی در درخواست بعدی رد شوند (حتی اگر پاک کردن Redis شکست بخورد).
///
/// قواعدی که به داده‌های بیرون از این Aggregate نیاز دارند در Handler بررسی می‌شوند:
///   - یکتایی UserName و UserCode
///   - ضد ارتقا: ویرایشگر خودش مجوز و دامنه‌ای را که اعطا می‌کند داشته باشد
///   - حفاظت از آخرین ادمین فعال
/// </summary>
public partial class PanelUserEntity
{
    public static PanelUserEntity Create(int personId, string userName, string passwordHash,
        string fullName, string? userCode, string? email, int actorId, DateTime now)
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
            Email = email?.Trim()!,   // ستون با 02 اختیاری است؛ نوع اصلی string
            IsActive = true,
            CreationTime = now,
            PermissionVersion = 1,
            UpdatedByPanelUserId = actorId,
            UpdatedAt = now,
        };
    }

    public void UpdateProfile(string fullName, string? userCode, string? email, int actorId, DateTime now)
    {
        FullName = fullName.Trim();
        UserCode = userCode?.Trim();
        Email = email?.Trim()!;
        Touch(actorId, now);
    }

    /// <summary>شعبهٔ پروفایل کاربر (نام و کد). روی دسترسی اثری ندارد، پس نسخهٔ دسترسی بالا نمی‌رود.</summary>
    public void SetBranch(string? branchCode, string? branchName, int actorId, DateTime now)
    {
        BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim();
        BranchName = string.IsNullOrWhiteSpace(branchName) ? null : branchName.Trim();
        Touch(actorId, now);
    }

    public void Activate(int actorId, DateTime now)
    {
        if (IsActive) return;
        IsActive = true;
        InvalidateSessions(actorId, now);
    }

    public void Deactivate(int actorId, DateTime now)
    {
        if (!IsActive) return;
        IsActive = false;
        InvalidateSessions(actorId, now);
    }

    /// <summary>Reset توسط ادمین یا تغییر توسط خود کاربر؛ همهٔ نشست‌ها باطل می‌شوند.</summary>
    public void ChangePasswordHash(string newPasswordHash, int actorId, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
            throw new IdentityDomainException(IdentityDomainErrors.InvalidUserData, "رمز جدید الزامی است.");
        PasswordHash = newPasswordHash;
        InvalidateSessions(actorId, now);
    }

    public void RecordLogin(DateTime now) => LastLoginAt = now;

    public void EnsureCanLogin()
    {
        if (!IsActive)
            throw new IdentityDomainException(IdentityDomainErrors.UserInactive, "حساب غیرفعال است.");
    }

    // ── انتساب نقش ─────────────────────────────────────────────

    public void AssignRole(RoleEntity role, AccessScope scope, int actorId, DateTime now)
    {
        role.EnsureAssignableWith(scope);

        if (PanelUserRoles.Any(r => r.RoleId == role.Id && r.Scope == scope))
            throw new IdentityDomainException(IdentityDomainErrors.RoleAlreadyAssigned,
                $"نقش «{role.PersianTitle}» با دامنهٔ {scope} قبلاً داده شده.");

        PanelUserRoles.Add(new PanelUserRoleEntity
        {
            RoleId = role.Id,
            Role = role,
            ScopeType = scope.Type,
            ScopeId = scope.Id,
            CreatedAt = now,
            CreatedByPanelUserId = actorId,
        });
        InvalidateSessions(actorId, now);
    }

    public void RemoveRole(int roleId, AccessScope scope, int actorId, DateTime now)
    {
        var assignment = PanelUserRoles.FirstOrDefault(r => r.RoleId == roleId && r.Scope == scope);
        if (assignment is null) return;

        PanelUserRoles.Remove(assignment);
        InvalidateSessions(actorId, now);
    }

    /// <summary>
    /// جایگزینی کامل انتساب‌ها (فرم کاربر). نقش‌ها باید از قبل بارگذاری شده باشند.
    /// </summary>
    public void ReplaceRoles(IReadOnlyCollection<(RoleEntity Role, AccessScope Scope)> assignments, int actorId, DateTime now)
    {
        foreach (var (role, scope) in assignments)
            role.EnsureAssignableWith(scope);

        var target = assignments.Select(a => (a.Role.Id, a.Scope)).ToHashSet();
        var current = PanelUserRoles.Select(r => (r.RoleId, r.Scope)).ToHashSet();
        if (target.SetEquals(current)) return;

        foreach (var r in PanelUserRoles.Where(r => !target.Contains((r.RoleId, r.Scope))).ToList())
            PanelUserRoles.Remove(r);

        foreach (var (role, scope) in assignments.Where(a => !current.Contains((a.Role.Id, a.Scope))))
            PanelUserRoles.Add(new PanelUserRoleEntity
            {
                RoleId = role.Id,
                Role = role,
                ScopeType = scope.Type,
                ScopeId = scope.Id,
                CreatedAt = now,
                CreatedByPanelUserId = actorId,
            });

        InvalidateSessions(actorId, now);
    }

    // ── override مجوز ─────────────────────────────────────────

    public void SetPermissionOverride(PermissionEntity permission, PermissionEffect effect, AccessScope scope,
        int actorId, DateTime now)
    {
        if (!permission.IsActive)
            throw new IdentityDomainException(IdentityDomainErrors.PermissionInactive, $"مجوز «{permission.Key}» غیرفعال است.");

        var existing = PanelUserPermissions.FirstOrDefault(p => p.PermissionId == permission.Id && p.Scope == scope);
        if (existing is not null)
        {
            if (existing.Effect == effect) return;
            existing.Effect = effect;
        }
        else
        {
            PanelUserPermissions.Add(new PanelUserPermissionEntity
            {
                PermissionId = permission.Id,
                Permission = permission,
                Effect = effect,
                ScopeType = scope.Type,
                ScopeId = scope.Id,
                CreatedAt = now,
                CreatedByPanelUserId = actorId,
            });
        }
        InvalidateSessions(actorId, now);
    }

    public void RemovePermissionOverride(int permissionId, AccessScope scope, int actorId, DateTime now)
    {
        var existing = PanelUserPermissions.FirstOrDefault(p => p.PermissionId == permissionId && p.Scope == scope);
        if (existing is null) return;

        PanelUserPermissions.Remove(existing);
        InvalidateSessions(actorId, now);
    }

    // ── نسخهٔ دسترسی ──────────────────────────────────────────

    /// <summary>
    /// نشست‌های قبلی را بی‌اعتبار می‌کند. برای تغییرهایی که از بیرون این Aggregate می‌آیند
    /// (تغییر مجوزهای نقش، غیرفعال شدن نقش یا مجوز) Handler این را برای همهٔ کاربران متأثر صدا می‌زند.
    /// </summary>
    public void InvalidateSessions(int? actorId, DateTime now)
    {
        PermissionVersion++;
        LastPermissionChangeAt = now;
        if (actorId is not null) Touch(actorId.Value, now);
    }

    private void Touch(int actorId, DateTime now)
    {
        UpdatedAt = now;
        UpdatedByPanelUserId = actorId;
    }
}
