namespace FacilityManagement.Services.ViewModels.InternalAuth;

/// <summary>
/// پاسخ Identity برای POST Internal/Authorization/Resolve (Admin.Api/Controllers/InternalAuthorizationController):
///   { isSuccess, statusCode, message, data: { panelUserId, userName, fullName, userCode, branchCode, branchName, permissionVersion, grants } }
/// هر grant: { key, effect (1 = Allow), scopeType (0 سراسری، 1 شعبه، 2 شرکت), scopeId } — دامنهٔ همهٔ کلیدها یکی است.
/// </summary>
public sealed class ResolveSessionResponse
{
    public bool IsSuccess { get; set; }

    public string? Message { get; set; }

    public ResolveSessionData? Data { get; set; }
}

public sealed class ResolveSessionData
{
    public int PanelUserId { get; set; }

    public string UserName { get; set; } = "";

    public string? FullName { get; set; }

    public string? UserCode { get; set; }

    public string? BranchCode { get; set; }

    public string? BranchName { get; set; }

    public int PermissionVersion { get; set; }

    public List<ResolveSessionGrant> Grants { get; set; } = new List<ResolveSessionGrant>();
}

public sealed class ResolveSessionGrant
{
    public string Key { get; set; } = "";

    /// <summary>۱ = Allow؛ Identity فعلاً فقط Allow می‌فرستد.</summary>
    public byte Effect { get; set; }

    public byte ScopeType { get; set; }

    public string? ScopeId { get; set; }
}
