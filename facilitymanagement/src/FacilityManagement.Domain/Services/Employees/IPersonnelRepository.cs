namespace FacilityManagement.Domain.Services.Employees;

/// <summary>پرسنل شرکت‌ها و نتیجهٔ بارگذاری‌های گروهی. پیاده‌سازی: Infrastructure/Repositories/Employees/PersonnelRepository.</summary>
public interface IPersonnelRepository
{
    IQueryable<PersonnelEntity> Personnel { get; }

    IQueryable<PersonnelImportBatchEntity> Imports { get; }

    void Add(PersonnelEntity person);

    void Add(PersonnelImportBatchEntity batch);
}
