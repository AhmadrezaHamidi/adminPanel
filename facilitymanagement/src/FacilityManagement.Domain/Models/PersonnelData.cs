namespace FacilityManagement.Domain.Models;

/// <summary>
/// مشخصات پرسنل (فیلدهای ۲۴۱ تا ۲۴۶) — هم فرم و هم هر ردیف فایل اکسل.
/// اعتبارسنجی و یکدست‌سازی: PersonnelRules.Normalize.
/// </summary>
public sealed record PersonnelData(string FullName, string NationalCode, string Mobile, string PersonnelCode, DateOnly HireDate, int Priority);
