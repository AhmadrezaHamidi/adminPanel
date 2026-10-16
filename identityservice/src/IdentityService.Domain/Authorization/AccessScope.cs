namespace IdentityService.Domain.Authorization;

/// <summary>دامنهٔ یک انتساب نقش یا override: سراسری، یک شعبه، یا یک شرکت.</summary>
public enum AccessScopeType : byte
{
    Global = 0,
    Branch = 1,
    Company = 2,
}

/// <summary>
/// دامنهٔ دسترسی. مقدار ScopeId برای شعبه کد شعبه و برای شرکت شناسهٔ شرکت در Facility است.
/// </summary>
public readonly record struct AccessScope
{
    public AccessScopeType Type { get; }
    public string? Id { get; }

    private AccessScope(AccessScopeType type, string? id)
    {
        Type = type;
        Id = id;
    }

    public static AccessScope Global { get; } = new(AccessScopeType.Global, null);

    public static AccessScope ForBranch(string branchCode) =>
        new(AccessScopeType.Branch, Required(branchCode, nameof(branchCode)));

    public static AccessScope ForCompany(string companyId) =>
        new(AccessScopeType.Company, Required(companyId, nameof(companyId)));

    public static AccessScope From(AccessScopeType type, string? id) => type switch
    {
        AccessScopeType.Global when id is null => Global,
        AccessScopeType.Global => throw new IdentityDomainException(IdentityDomainErrors.InvalidScope, "دامنهٔ سراسری شناسه ندارد."),
        AccessScopeType.Branch => ForBranch(id!),
        AccessScopeType.Company => ForCompany(id!),
        _ => throw new IdentityDomainException(IdentityDomainErrors.InvalidScope, $"نوع دامنهٔ نامعتبر: {type}"),
    };

    /// <summary>آیا این دامنه منبع هدف را پوشش می‌دهد؟</summary>
    public bool Covers(ResourceScope resource) => Type switch
    {
        AccessScopeType.Global => true,
        AccessScopeType.Branch => resource.BranchCode is not null && resource.BranchCode == Id,
        AccessScopeType.Company => resource.CompanyId is not null && resource.CompanyId == Id,
        _ => false,
    };

    private static string Required(string? value, string name)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new IdentityDomainException(IdentityDomainErrors.InvalidScope, $"{name} برای این دامنه الزامی است.");
        return value.Trim();
    }

    public override string ToString() => Type == AccessScopeType.Global ? "Global" : $"{Type}:{Id}";
}

/// <summary>
/// شناسنامهٔ دامنه‌ای منبع هدف. مثلاً یک شرکت هم کد شعبه دارد و هم شناسهٔ خودش،
/// پس هم کاربر آن شعبه و هم کاربر آن شرکت پوشش داده می‌شوند.
/// برای منابع بدون دامنه (مثل نقش‌ها و کاربران پنل) از <see cref="None"/> استفاده کن؛
/// در این حالت فقط دامنهٔ سراسری پوشش می‌دهد.
/// </summary>
public readonly record struct ResourceScope(string? BranchCode, string? CompanyId)
{
    public static ResourceScope None { get; } = new(null, null);
}
