namespace FacilityManagement.Common.Authorization;

/// <summary>دامنهٔ دادهٔ کاربر پنل (از Role.AllowedScopeType).</summary>
public enum PanelScopeType : byte
{
    Global = 0,
    Branch = 1,
    Company = 2,
}

/// <summary>
/// دسترسی مؤثر یک کاربر پنل: کلیدهای نقش‌های فعالش (PanelUserRole ← RolePanelMenu ← PanelMenu.ActionName)
/// و یک دامنه برای همهٔ کلیدها: سراسری، شعبهٔ خودش (PanelUser.BranchCode) یا شرکت خودش (PanelUser.CompanyId).
/// </summary>
public sealed record PanelAccess(
    int PanelUserId,
    string UserName,
    string? FullName,
    string? UserCode,
    string? BranchCode,
    string? BranchName,
    PanelScopeType ScopeType,
    string? ScopeId,
    IReadOnlySet<string> Keys)
{
    /// <summary>این کلید را (در دامنهٔ خودش) دارد؟</summary>
    public bool Has(string key) => Keys.Contains(key);

    /// <summary>این کلید را روی این منبع دارد؟ (شرکت هم کد شعبه دارد و هم شناسهٔ خودش)</summary>
    public bool Can(string key, string? branchCode, string? companyId) => Has(key) && ScopeType switch
    {
        PanelScopeType.Global => true,
        PanelScopeType.Branch => branchCode != null && branchCode == ScopeId,
        PanelScopeType.Company => companyId != null && companyId == ScopeId,
        _ => false,
    };
}
