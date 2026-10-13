using System.Text.RegularExpressions;

namespace FacilityService.Domain.AdminPanel;

/// <summary>مشخصات پرسنل (فیلدهای ۲۴۱ تا ۲۴۶) — هم فرم و هم هر ردیف فایل اکسل.</summary>
public sealed record PersonnelData(string FullName, string NationalCode, string Mobile, string PersonnelCode, DateOnly HireDate, int Priority)
{
    public static readonly DateOnly MinHireDate = Jalali.ToDate(1350, 1, 1);

    public PersonnelData Normalize(DateOnly today)
    {
        var d = this with
        {
            FullName = (FullName ?? "").Trim(),
            NationalCode = (NationalCode ?? "").Trim(),
            Mobile = (Mobile ?? "").Trim(),
            PersonnelCode = (PersonnelCode ?? "").Trim(),
        };
        if (!Regex.IsMatch(d.FullName, @"^[؀-ۿ‌\s]{3,60}$")) throw new FacilityDomainException("نام و نام خانوادگی: ۳ تا ۶۰ حرف فارسی.");
        if (!Regex.IsMatch(d.NationalCode, @"^\d{10}$")) throw new FacilityDomainException("کد ملی باید ۱۰ رقم باشد.");
        if (!Regex.IsMatch(d.Mobile, @"^09\d{9}$")) throw new FacilityDomainException("شماره موبایل باید ۱۱ رقم و با ۰۹ شروع شود.");
        if (!Regex.IsMatch(d.PersonnelCode, @"^[a-zA-Z0-9\-_]{1,20}$")) throw new FacilityDomainException("کد پرسنلی: ۱ تا ۲۰ حرف لاتین، عدد، - و _.");
        if (d.HireDate > today) throw new FacilityDomainException("تاریخ استخدام نمی‌تواند در آینده باشد.");
        if (d.HireDate < MinHireDate) throw new FacilityDomainException("تاریخ استخدام باید بعد از ۱۳۵۰/۰۱/۰۱ باشد.");
        if (d.Priority is < 1 or > 999) throw new FacilityDomainException("اولویت تخصیص باید بین ۱ تا ۹۹۹ باشد.");
        return d;
    }
}

/// <summary>پرسنل معرفی‌شدهٔ شرکت. جریان: در انتظار تأیید مدیر شرکت ← تأیید/رد؛ ردشده با «اصلاح و ارسال دوباره» برمی‌گردد.</summary>
public class Personnel : VersionedEntity
{
    public long Id { get; private set; }
    public long CompanyId { get; private set; }
    public int Priority { get; private set; }
    public string FullName { get; private set; } = null!;
    public string NationalCode { get; private set; } = null!;
    public string Mobile { get; private set; } = null!;
    public string PersonnelCode { get; private set; } = null!;
    public DateOnly HireDate { get; private set; }
    public PersonnelStatus Status { get; private set; } = PersonnelStatus.PendingManager;
    public string? RejectReason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public Registrar Registrar { get; private set; } = null!;
    public long? ImportBatchId { get; private set; }
    public string? DeleteDescription { get; private set; }
    public long? DeleteFileId { get; private set; }
    public StoredFile? DeleteFile { get; private set; }
    public List<PersonnelHistory> History { get; private set; } = [];

    private Personnel() { }

    /// <param name="data">قبلاً با <see cref="PersonnelData.Normalize"/> اعتبارسنجی شده</param>
    public static Personnel Create(long companyId, PersonnelData data, Registrar by, DateTime now, long? importBatchId = null)
    {
        var p = new Personnel { CompanyId = companyId, Registrar = by, CreatedAt = now, ImportBatchId = importBatchId };
        p.Set(data);
        p.History.Add(new PersonnelHistory(null, PersonnelStatus.PendingManager, null, null, by, now));
        return p;
    }

    /// <summary>ویرایش؛ برای فرد ردشده «اصلاح و ارسال دوباره» (← در انتظار تأیید مدیر). فرد تأییدشده یا قفل‌شده قابل ویرایش نیست.</summary>
    public void Edit(PersonnelData data, bool isLocked, Registrar by, DateTime now)
    {
        EnsureNotDeleted();
        if (isLocked) throw new FacilityDomainException("این فرد در درخواست وام استفاده شده و ویرایش او ممکن نیست.");
        if (Status == PersonnelStatus.Approved) throw new FacilityDomainException("فرد تأییدشده قابل ویرایش نیست.");
        Set(data);
        if (Status == PersonnelStatus.Rejected)
        {
            History.Add(new PersonnelHistory(PersonnelStatus.Rejected, PersonnelStatus.PendingManager, null, "اصلاح و ارسال دوباره", by, now));
            Status = PersonnelStatus.PendingManager;
            RejectReason = null;
            DecidedAt = null;
        }
        Bump();
    }

    /// <summary>US-D1: تأیید یا رد مدیر شرکت. فقط از «در انتظار».</summary>
    public bool TryDecide(bool approve, string? reasonTitle, string? description, Registrar by, DateTime now)
    {
        if (Status != PersonnelStatus.PendingManager) return false;
        var to = approve ? PersonnelStatus.Approved : PersonnelStatus.Rejected;
        History.Add(new PersonnelHistory(Status, to, reasonTitle, description, by, now));
        Status = to;
        DecidedAt = now;
        RejectReason = approve ? null : reasonTitle ?? description;
        Bump();
        return true;
    }

    public PersonnelStatus Delete(string description, StoredFile file, bool isLocked, Registrar by, DateTime now)
    {
        EnsureNotDeleted();
        if (isLocked) throw new FacilityDomainException("این فرد در درخواست وام استفاده شده و حذف او ممکن نیست.");
        description = (description ?? "").Trim();
        if (description.Length is < 5 or > 500) throw new FacilityDomainException("درج توضیحات حذف (۵ تا ۵۰۰ حرف) الزامی است.");
        var before = Status;
        History.Add(new PersonnelHistory(Status, PersonnelStatus.Deleted, null, description, by, now));
        Status = PersonnelStatus.Deleted;
        DeleteDescription = description;
        DeleteFile = file;
        Bump();
        return before;
    }

    /// <summary>بازگردانی حذف از گزارش تغییرات.</summary>
    public void Undelete(PersonnelStatus status, Registrar by, DateTime now)
    {
        if (Status != PersonnelStatus.Deleted) throw new FacilityDomainException("این فرد حذف‌شده نیست.");
        History.Add(new PersonnelHistory(PersonnelStatus.Deleted, status, null, "بازگردانی", by, now));
        Status = status;
        DeleteDescription = null;
        Bump();
    }

    private void Set(PersonnelData d)
    {
        FullName = d.FullName;
        NationalCode = d.NationalCode;
        Mobile = d.Mobile;
        PersonnelCode = d.PersonnelCode;
        HireDate = d.HireDate;
        Priority = d.Priority;
    }

    private void EnsureNotDeleted()
    {
        if (Status == PersonnelStatus.Deleted) throw FacilityDomainException.NotFound("پرسنل یافت نشد.");
    }
}

public class PersonnelHistory
{
    public long Id { get; private set; }
    public long PersonnelId { get; private set; }
    public PersonnelStatus? From { get; private set; }
    public PersonnelStatus To { get; private set; }
    public string? Reason { get; private set; }
    public string? Description { get; private set; }
    public Registrar By { get; private set; } = null!;
    public DateTime At { get; private set; }

    private PersonnelHistory() { }

    public PersonnelHistory(PersonnelStatus? from, PersonnelStatus to, string? reason, string? description, Registrar by, DateTime at)
    {
        From = from;
        To = to;
        Reason = reason;
        Description = description;
        By = by;
        At = at;
    }
}

/// <summary>نتیجهٔ بارگذاری گروهی (US-E2) برای GET Personnel/Imports/{id}.</summary>
public class PersonnelImportBatch
{
    public long Id { get; private set; }
    public long CompanyId { get; private set; }
    public string FileName { get; private set; } = null!;
    public int TotalRows { get; private set; }
    public int Accepted { get; private set; }
    public int Rejected { get; private set; }

    /// <summary>خطاها به‌صورت JSON: [{row, column, message}]</summary>
    public string ErrorsJson { get; private set; } = "[]";

    public Registrar Registrar { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    private PersonnelImportBatch() { }

    public PersonnelImportBatch(long companyId, string fileName, Registrar by, DateTime at)
    {
        CompanyId = companyId;
        FileName = fileName;
        Registrar = by;
        CreatedAt = at;
    }

    public void Complete(int total, int accepted, string errorsJson)
    {
        TotalRows = total;
        Accepted = accepted;
        Rejected = total - accepted;
        ErrorsJson = errorsJson;
    }
}
