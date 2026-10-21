namespace FacilityManagement.Domain.Services.Companies;

/// <summary>
/// شرکت‌ها، میانگین موجودی و مستنداتش. پیاده‌سازی: Infrastructure/Repositories/Companies/CompanyRepository.
/// </summary>
public interface ICompanyRepository
{
    /// <summary>همهٔ شرکت‌ها (حذف‌شده‌ها هم؛ فیلتر DeletedAt با فراخوان است).</summary>
    IQueryable<CompanyEntity> Companies { get; }

    /// <summary>شرکت‌ها با طرح‌ها، میانگین‌ها، لغو (و فایل نامه‌اش) و فایل تفاهم‌نامه.</summary>
    IQueryable<CompanyEntity> CompaniesWithDetails { get; }

    IQueryable<BalanceDocumentEntity> BalanceDocuments { get; }

    void Add(CompanyEntity company);

    void Add(BalanceDocumentEntity document);

    void Remove(BalanceDocumentEntity document);
}
