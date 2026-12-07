namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>یک قرارداد تسهیلات یک نفر، همان‌طور که سامانهٔ صادرکنندهٔ قرارداد برمی‌گرداند.</summary>
public sealed record FacilityContract(
    string Id,
    string NationalCode,
    string Mobile,
    string FirstName,
    string LastName,
    string FacilityNumber,
    string FacilityTypeCode,
    string FacilityTypeTitle,
    string BranchCode,
    string BranchName,
    decimal Amount,
    string ContractNumber,
    long? FileSize);

/// <summary>نوع تسهیلات برای فیلتر، مثل نگین امید یا نگین زرین.</summary>
public sealed record FacilityType(string Code, string Title);

/// <summary>شعبه برای فیلتر؛ در صفحه «کد + نام» نمایش داده می‌شود (مثلاً «001 شعبه مرکزی»).</summary>
public sealed record Branch(string Code, string Name)
{
    public string Display => $"{Code} {Name}";
}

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

public sealed record ContractPage(IReadOnlyList<FacilityContract> Items, int Total, int Page, int PageSize);
