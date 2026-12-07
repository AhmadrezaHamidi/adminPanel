namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>
/// سامانه‌ای که قرارداد نگین امید/زرین و فایلش را دارد. این سرویس فقط از طریق همین interface به آن وصل است؛
/// وقتی API واقعی معلوم شد، فقط یک پیاده‌سازی جدید (adapter) اضافه می‌شود.
/// </summary>
public interface IFacilityContractSource
{
    /// <summary>جست‌وجو با فیلترهای دقیق؛ <see cref="ContractQuery.BranchCode"/> اگر پر باشد باید رعایت شود.</summary>
    Task<ContractPage> SearchAsync(ContractQuery query, CancellationToken ct);

    Task<FacilityContract?> FindAsync(string id, CancellationToken ct);

    /// <summary>فایل PDF قرارداد؛ <c>null</c> یعنی فایل ندارد.</summary>
    Task<Stream?> OpenFileAsync(string id, CancellationToken ct);

    Task<IReadOnlyList<FacilityType>> FacilityTypesAsync(CancellationToken ct);

    Task<IReadOnlyList<Branch>> BranchesAsync(CancellationToken ct);
}
