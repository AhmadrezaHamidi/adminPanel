using System.Text.RegularExpressions;

namespace FacilityManagement.Domain.Rules;

/// <summary>
/// قاعده‌های پرسنل (PersonnelEntity). چرخهٔ تأیید ندارد: هر فرد ثبت‌شده مستقیم فعال است؛
/// ویرایش فرد قدیمیِ «در انتظار/ردشده» او را فعال می‌کند.
/// </summary>
public static class PersonnelRules
{
    public static readonly DateOnly MinHireDate = Jalali.ToDate(1350, 1, 1);

    /// <summary>یکدست‌سازی و اعتبارسنجی دادهٔ فرم یا یک ردیف اکسل.</summary>
    public static PersonnelData Normalize(this PersonnelData data, DateOnly today)
    {
        var d = data with
        {
            FullName = (data.FullName ?? "").Trim(),
            NationalCode = (data.NationalCode ?? "").Trim(),
            Mobile = (data.Mobile ?? "").Trim(),
            PersonnelCode = (data.PersonnelCode ?? "").Trim(),
        };
        if (!Regex.IsMatch(d.FullName, @"^[؀-ۿ‌\s]{3,60}$")) throw new FacilityDomainException("نام و نام خانوادگی: ۳ تا ۶۰ حرف فارسی.");
        if (!Regex.IsMatch(d.NationalCode, @"^\d{10}$")) throw new FacilityDomainException("کد ملی باید ۱۰ رقم باشد.");
        if (!Helpers.NationalCode.IsValid(d.NationalCode)) throw new FacilityDomainException("کد ملی معتبر نیست.");
        if (!Regex.IsMatch(d.Mobile, @"^09\d{9}$")) throw new FacilityDomainException("شماره موبایل باید ۱۱ رقم و با ۰۹ شروع شود.");
        if (!Regex.IsMatch(d.PersonnelCode, @"^[a-zA-Z0-9\-_]{1,20}$")) throw new FacilityDomainException("کد پرسنلی: ۱ تا ۲۰ حرف لاتین، عدد، - و _.");
        if (d.HireDate > today) throw new FacilityDomainException("تاریخ استخدام نمی‌تواند در آینده باشد.");
        if (d.HireDate < MinHireDate) throw new FacilityDomainException("تاریخ استخدام باید بعد از ۱۳۵۰/۰۱/۰۱ باشد.");
        if (d.Priority is < 1 or > 999) throw new FacilityDomainException("اولویت تخصیص باید بین ۱ تا ۹۹۹ باشد.");
        return d;
    }

    /// <param name="data">قبلاً با <see cref="Normalize"/> اعتبارسنجی شده</param>
    public static PersonnelEntity Create(long companyId, PersonnelData data, Registrar by, DateTime now, long? importBatchId = null)
    {
        var person = new PersonnelEntity
        {
            CompanyId = companyId,
            Status = PersonnelStatus.Approved,
            Registrar = by,
            CreatedAt = now,
            ImportBatchId = importBatchId,
        };
        Set(person, data);
        person.History.Add(NewHistory(null, PersonnelStatus.Approved, null, null, by, now));
        return person;
    }

    /// <summary>ویرایش (و بازگردانی ویرایش از گزارش تغییرات). فرد قفل‌شده (استفاده‌شده در درخواست وام) قابل ویرایش نیست.</summary>
    public static void Edit(this PersonnelEntity person, PersonnelData data, bool isLocked, Registrar by, DateTime now)
    {
        EnsureNotDeleted(person);
        if (isLocked) throw new FacilityDomainException("این فرد در درخواست وام استفاده شده و ویرایش او ممکن نیست.");
        Set(person, data);
        if (person.Status != PersonnelStatus.Approved)
        {
            // دادهٔ قدیمی از دورهٔ چرخهٔ تأیید: ویرایش فرد را فعال می‌کند.
            person.History.Add(NewHistory(person.Status, PersonnelStatus.Approved, null, "فعال‌سازی با ویرایش", by, now));
            person.Status = PersonnelStatus.Approved;
            person.RejectReason = null;
        }
        person.Bump();
    }

    /// <returns>وضعیت قبل از حذف (برای بازگردانی).</returns>
    public static PersonnelStatus Delete(this PersonnelEntity person, string description, StoredFileEntity file, bool isLocked, Registrar by, DateTime now)
    {
        EnsureNotDeleted(person);
        if (isLocked) throw new FacilityDomainException("این فرد در درخواست وام استفاده شده و حذف او ممکن نیست.");
        description = (description ?? "").Trim();
        if (description.Length is < 5 or > 500) throw new FacilityDomainException("درج توضیحات حذف (۵ تا ۵۰۰ حرف) الزامی است.");
        var before = person.Status;
        person.History.Add(NewHistory(person.Status, PersonnelStatus.Deleted, null, description, by, now));
        person.Status = PersonnelStatus.Deleted;
        person.DeleteDescription = description;
        person.DeleteFile = file;
        person.Bump();
        return before;
    }

    /// <summary>بازگردانی حذف از گزارش تغییرات.</summary>
    public static void Undelete(this PersonnelEntity person, PersonnelStatus status, Registrar by, DateTime now)
    {
        if (person.Status != PersonnelStatus.Deleted) throw new FacilityDomainException("این فرد حذف‌شده نیست.");
        if (status == PersonnelStatus.Deleted || !Enum.IsDefined(status)) throw new FacilityDomainException("وضعیت بازگردانی نامعتبر است.");
        person.History.Add(NewHistory(PersonnelStatus.Deleted, status, null, "بازگردانی", by, now));
        person.Status = status;
        person.DeleteDescription = null;
        // فایل مستند حذف در StoredFiles می‌ماند؛ فقط ارجاع فرد به آن برداشته می‌شود (مثل توضیح حذف).
        person.DeleteFile = null;
        person.DeleteFileId = null;
        person.Bump();
    }

    private static void Set(PersonnelEntity person, PersonnelData d)
    {
        person.FullName = d.FullName;
        person.NationalCode = d.NationalCode;
        person.Mobile = d.Mobile;
        person.PersonnelCode = d.PersonnelCode;
        person.HireDate = d.HireDate;
        person.Priority = d.Priority;
    }

    private static PersonnelHistoryEntity NewHistory(PersonnelStatus? from, PersonnelStatus to, string? reason, string? description, Registrar by, DateTime at) =>
        new PersonnelHistoryEntity { From = from, To = to, Reason = reason, Description = description, By = by, At = at };

    private static void EnsureNotDeleted(PersonnelEntity person)
    {
        if (person.Status == PersonnelStatus.Deleted) throw FacilityDomainException.NotFound("پرسنل یافت نشد.");
    }
}
