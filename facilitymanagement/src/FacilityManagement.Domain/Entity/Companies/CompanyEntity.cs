namespace FacilityManagement.Domain.Entity;

/// <summary>
/// شرکت طرف تفاهم‌نامه. دامنهٔ دسترسی: BranchCode (کاربر شعبه) و Id (مدیر و منابع انسانی شرکت).
/// قاعده‌ها: Rules/Companies/CompanyRules.
/// </summary>
public partial class CompanyEntity : VersionedEntity
{
    public long Id { get; set; }

    public int SchemeId { get; set; }

    public string Name { get; set; } = null!;

    public string NationalId { get; set; } = null!;

    public string AgreementNumber { get; set; } = null!;

    public string AccountNumber { get; set; } = null!;

    public DateOnly ContractDate { get; set; }

    public DateOnly AccountOpeningDate { get; set; }

    public bool SalaryFromSepah { get; set; }

    public string BranchCode { get; set; } = null!;

    public CompanyStatus Status { get; set; } = CompanyStatus.Active;

    public Registrar Registrar { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public long? AgreementFileId { get; set; }

    public DateTime? DeletedAt { get; set; }

    public string? DeleteDescription { get; set; }

    /// <summary>نسخهٔ جدا برای جدول میانگین‌ها تا ویرایش فرم شرکت و ثبت میانگین هم‌زمان با هم تداخل نکنند.</summary>
    public int BalancesVersion { get; set; } = 1;

    /// <summary>حذف نرم شده؟ ستون نیست.</summary>
    public bool IsDeleted => DeletedAt != null;

    public virtual StoredFileEntity? AgreementFile { get; set; }

    public virtual CompanyCancellationEntity? Cancellation { get; set; }

    public virtual ICollection<CompanyPlanEntity> Plans { get; set; } = new List<CompanyPlanEntity>();

    public virtual ICollection<MonthlyBalanceEntity> Balances { get; set; } = new List<MonthlyBalanceEntity>();
}
