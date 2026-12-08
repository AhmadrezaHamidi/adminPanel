namespace OmidBank.BackOffice.Identity.Client;

/// <summary>Claimهایی که از نتیجهٔ BackOfficeIdentity ساخته می‌شوند.</summary>
public static class PanelClaimTypes
{
    public const string UserId = "sub";
    public const string UserName = "name";
    public const string SessionId = "sid";
    public const string Permission = "perm";
    public const string ScopeType = "scope_type";
    public const string ScopeId = "scope_id";
    public const string BranchCode = "branch_code";
    public const string MustChangePassword = "must_change_password";
}
