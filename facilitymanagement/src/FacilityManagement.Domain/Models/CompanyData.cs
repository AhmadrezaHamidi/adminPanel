namespace FacilityManagement.Domain.Models;

/// <summary>مشخصات قابل ویرایش شرکت (فرم ثبت و ویرایش، فیلدهای ۲۱۷ تا ۲۳۱). اعتبارسنجی در CompanyRules.</summary>
public sealed record CompanyData(
    string Name, string AgreementNumber, string AccountNumber, DateOnly ContractDate, DateOnly AccountOpeningDate,
    bool SalaryFromSepah, IReadOnlyList<int> PlanIds);
