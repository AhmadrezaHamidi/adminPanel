namespace FacilityService.Domain.Events.Employees;

public sealed record PersonnelSnapshot(string FullName, string NationalCode, string Mobile, string PersonnelCode, DateOnly HireDate,
    int Priority, PersonnelStatus Status);

/// <summary>معرفی تکی پرسنل (بارگذاری گروهی یک رویداد خلاصه دارد: <see cref="PersonnelImportCompleted"/>).</summary>
public sealed record PersonnelIntroduced(long CompanyId, string FullName, Registrar By, DateTime At) : DomainEvent;

/// <param name="Resubmitted">فرد ردشده بود و با این ویرایش دوباره برای تأیید رفت.</param>
public sealed record PersonnelEdited(long PersonnelId, long CompanyId, string FullName, bool Resubmitted,
    PersonnelSnapshot Before, PersonnelSnapshot After, Registrar By, DateTime At) : DomainEvent;

public sealed record PersonnelDecided(long PersonnelId, long CompanyId, string FullName, bool Approved, string? ReasonTitle,
    Registrar By, DateTime At) : DomainEvent;

public sealed record PersonnelDeleted(long PersonnelId, long CompanyId, string FullName, string Description, PersonnelStatus StatusBefore,
    Registrar By, DateTime At) : DomainEvent;

public sealed record PersonnelImportCompleted(long CompanyId, int Accepted, int TotalRows, Registrar By, DateTime At) : DomainEvent;
