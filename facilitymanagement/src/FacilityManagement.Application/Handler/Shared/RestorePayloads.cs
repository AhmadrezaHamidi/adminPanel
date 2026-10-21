namespace FacilityManagement.Application.Handler.Shared;

/// <summary>
/// Q16 (تصمیم ۲۰۲۶-۱۰-۲۱): فقط ویرایش و حذف دادهٔ ثابت قابل بازگردانی است؛ هیچ تصمیم تأیید/رد و هیچ عملیات وام
/// (ثبت، لغو، افزودن/حذف فرد، مرحلهٔ پس از تأیید) و لغو قرارداد بازگردانی ندارد.
/// RestoreKind هر ردیف گزارش تغییرات یکی از این‌هاست؛ null یعنی غیرقابل بازگردانی.
/// </summary>
public static class RestoreKinds
{
    public const string CompanyEdit = "company-edit";
    public const string CompanyDelete = "company-delete";
    public const string Balances = "balances";
    public const string DocumentDelete = "document-delete";
    public const string PersonnelEdit = "personnel-edit";
    public const string PersonnelDelete = "personnel-delete";
    public const string BasicInfo = "basic-info";

    public static readonly string[] All = { CompanyEdit, CompanyDelete, Balances, DocumentDelete, PersonnelEdit, PersonnelDelete, BasicInfo };
}

// AfterVersion: نسخهٔ رکورد درست بعد از همین تغییر. اگر نسخهٔ فعلی با آن یکی نباشد، کسی بعداً رکورد را عوض کرده
// و بازگردانی رد می‌شود تا تغییرات بعدی دیگران بی‌صدا پاک نشود.

public sealed record CompanyEditRestorePayload(
    long CompanyId, int AfterVersion, string Name, string AgreementNumber, string AccountNumber,
    DateOnly ContractDate, DateOnly AccountOpeningDate, bool SalaryFromSepah, IReadOnlyList<int> PlanIds);

public sealed record CompanyDeleteRestorePayload(long CompanyId, CompanyStatus Status, int AfterVersion);

public sealed record DocumentDeleteRestorePayload(long CompanyId, string? Month, int DocumentTypeId, string? Description, long FileId);

public sealed record PersonnelEditRestorePayload(
    long PersonnelId, int AfterVersion, string FullName, string NationalCode, string Mobile, string PersonnelCode,
    DateOnly HireDate, int Priority);

public sealed record UsableRowValue(int TermMonths, ContractType ContractType, decimal Rate, decimal UsablePercent);

/// <summary>همهٔ تنظیمات قابل ویرایش طرح (US-A2)؛ هم «مقدار قبلی» گزارش و هم دادهٔ بازگردانی.</summary>
public sealed record SchemeSettingsValues(
    IReadOnlyList<ContractType> ContractTypes, decimal QardHasanRate, IReadOnlyList<decimal> MurabahaRates,
    IReadOnlyList<int> RepaymentTermsMonths, decimal SalaryFromSepahMultiplierYes, decimal SalaryFromSepahMultiplierNo,
    int ContractDurationMonths, int GraceMonthsAfterExpiry, int MaxPlansPerCompany, int PersonnelIntroductionDelayMonths,
    int WaitingPeriodDays, IReadOnlyList<UsableRowValue> UsableTable)
{
    public static SchemeSettingsValues Of(SchemeSettingsEntity s) => new SchemeSettingsValues(
        s.ContractTypes.ToList(), s.QardHasanRate, s.MurabahaRates.ToList(), s.RepaymentTermsMonths.ToList(),
        s.SalaryFromSepahMultiplierYes, s.SalaryFromSepahMultiplierNo, s.ContractDurationMonths, s.GraceMonthsAfterExpiry,
        s.MaxPlansPerCompany, s.PersonnelIntroductionDelayMonths, s.WaitingPeriodDays,
        s.Plans.Where(p => p.IsActive).Select(p => new UsableRowValue(p.TermMonths, p.ContractType, p.Rate, p.UsablePercent)).ToList());

    public void ApplyTo(SchemeSettingsEntity s) => s.Update(
        ContractTypes, QardHasanRate, MurabahaRates, RepaymentTermsMonths, SalaryFromSepahMultiplierYes, SalaryFromSepahMultiplierNo,
        ContractDurationMonths, GraceMonthsAfterExpiry, MaxPlansPerCompany, PersonnelIntroductionDelayMonths, WaitingPeriodDays,
        UsableTable.Select(u => new UsablePercentRow(u.TermMonths, u.ContractType, u.Rate, u.UsablePercent)).ToList());
}

/// <param name="Title">فقط برای ویرایش از فرم طرح (SaveScheme)؛ null برای «اطلاعات پایه».</param>
public sealed record BasicInfoRestorePayload(int SchemeId, int AfterVersion, SchemeSettingsValues Values, string? Title = null, bool? IsActive = null);
