using OmidBank.BackOffice.Identity.Client;

namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>
/// قاعدهٔ محدوده (سمت سرور): ادمین و شعبهٔ دیجیتال (نقش Global) همه را می‌بینند؛ کاربر شعبه (نقش Branch) فقط
/// قراردادهای شعبهٔ خودش را، که کدش از پروفایل کاربر در BackOfficeIdentity می‌آید (ScopeId). محدودهٔ شرکت یا
/// محدودهٔ بدون شناسه هیچ قراردادی نمی‌بیند.
/// </summary>
public sealed record ContractScope(PanelScope Type, string? BranchCode)
{
    public static ContractScope Of(PanelScope type, string? scopeId) => new(type, Clean(scopeId));

    /// <summary>کد شعبه‌ای که جست‌وجو باید با آن انجام شود؛ <c>false</c> یعنی نتیجه خالی است.</summary>
    public bool TryBranchFilter(string? requestedBranch, out string? branch)
    {
        requestedBranch = Clean(requestedBranch);
        branch = null;
        switch (Type)
        {
            case PanelScope.Global:
                branch = requestedBranch;
                return true;
            case PanelScope.Branch when BranchCode is not null:
                if (requestedBranch is not null && requestedBranch != BranchCode)
                    return false;
                branch = BranchCode;
                return true;
            default:
                return false;
        }
    }

    public bool CanSee(FacilityContract contract) => Type switch
    {
        PanelScope.Global => true,
        PanelScope.Branch => BranchCode is not null && contract.BranchCode == BranchCode,
        _ => false
    };

    internal static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
