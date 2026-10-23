namespace FacilityService.Domain.Events.Companies;

/// <summary>عکس فوری فیلدهای ویرایش‌پذیر شرکت (مقدار قبلی/جدید گزارش تغییرات).</summary>
public sealed record CompanySnapshot(string Name, string AgreementNumber, string AccountNumber, DateOnly ContractDate,
    DateOnly AccountOpeningDate, bool SalaryFromSepah, List<int> Plans);

/// <summary>ثبت شرکت جدید. شناسه پیش از ذخیره ساخته نشده، پس خود Aggregate همراه رویداد داخلی است (برای گزارش تغییرات).</summary>
public sealed record CompanyRegistered(Company Company, Registrar By, DateTime At) : DomainEvent;

public sealed record CompanyUpdated(long CompanyId, CompanySnapshot Before, CompanySnapshot After, Registrar By, DateTime At) : DomainEvent;

public sealed record CompanyContractCancelled(long CompanyId, string ReasonTitle, Registrar By, DateTime At) : DomainEvent;

public sealed record CompanyDeleted(long CompanyId, string Description, Registrar By, DateTime At) : DomainEvent;

public sealed record BalanceChange(string Month, long? Before, long? After);

/// <summary>ثبت میانگین موجودی ماه‌ها؛ فقط وقتی حداقل یک ماه واقعاً عوض شده.</summary>
public sealed record MonthlyBalancesSet(long CompanyId, IReadOnlyList<BalanceChange> Changes,
    IReadOnlyDictionary<string, long> Before, IReadOnlyDictionary<string, long> After, Registrar By, DateTime At) : DomainEvent;

public sealed record BalanceDocumentsAttached(long CompanyId, IReadOnlyList<string> FileNames, Registrar By, DateTime At) : DomainEvent;

public sealed record BalanceDocumentRemoved(long CompanyId, string FileName, Registrar By, DateTime At) : DomainEvent;
