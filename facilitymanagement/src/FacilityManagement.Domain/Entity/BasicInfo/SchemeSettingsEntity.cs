namespace FacilityManagement.Domain.Entity;

/// <summary>
/// تنظیمات اطلاعات پایهٔ هر طرح (US-A2). نرخ‌ها و درصدها به «درصد» هستند (۴ یعنی ۴٪) — مثل نمونهٔ پنل و فرانت.
/// قاعده‌ها: Rules/BasicInfo/SchemeSettingsRules.
/// </summary>
public partial class SchemeSettingsEntity : VersionedEntity
{
    public int SchemeId { get; set; }

    public List<ContractType> ContractTypes { get; set; } = new List<ContractType>();

    public decimal QardHasanRate { get; set; }

    public List<decimal> MurabahaRates { get; set; } = new List<decimal>();

    public List<int> RepaymentTermsMonths { get; set; } = new List<int>();

    public decimal SalaryFromSepahMultiplierYes { get; set; } = 1;

    public decimal SalaryFromSepahMultiplierNo { get; set; } = 1;

    public int ContractDurationMonths { get; set; } = 12;

    public int GraceMonthsAfterExpiry { get; set; }

    public int MaxPlansPerCompany { get; set; } = 1;

    public int PersonnelIntroductionDelayMonths { get; set; }

    public int WaitingPeriodDays { get; set; }

    /// <summary>بی‌استفاده: مرحلهٔ «تأیید شعبهٔ دیجیتال» حذف شد. ستون برای سازگاری دیتابیس می‌ماند (بدون Migration).</summary>
    public bool DigitalApprovalEnabled { get; set; }

    public virtual ICollection<SchemePlanEntity> Plans { get; set; } = new List<SchemePlanEntity>();
}
