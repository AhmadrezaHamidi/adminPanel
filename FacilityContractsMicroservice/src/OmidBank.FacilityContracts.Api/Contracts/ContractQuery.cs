namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>
/// فیلتر جست‌وجو بعد از اعمال محدودهٔ کاربر: برای کاربر شعبه، <see cref="BranchCode"/> همیشه شعبهٔ خودش است.
/// </summary>
public sealed record ContractQuery(
    string? FacilityTypeCode,
    string? BranchCode,
    string? NationalCode,
    string? Mobile,
    string? FacilityNumber,
    int Page,
    int PageSize);
