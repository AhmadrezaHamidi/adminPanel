namespace FacilityService.Domain.AdminPanel;

/// <summary>«ثبت‌کننده / تصمیم‌گیرنده»: نام و کد کاربر + نام و کد شعبه در لحظهٔ عملیات (عکس فوری، نه کلید خارجی).</summary>
public sealed record Registrar(int PanelUserId, string UserName, string? UserCode, string? BranchName, string? BranchCode);

/// <summary>
/// همزمانی خوش‌بینانه: Version با هر تغییر یک واحد زیاد می‌شود و EF آن را Concurrency Token می‌گیرد.
/// RowVersion در API همین عدد به‌صورت رشته است (روی SQL Server و SQLite یکسان کار می‌کند).
/// </summary>
public abstract class VersionedEntity
{
    public int Version { get; protected set; } = 1;

    public string RowVersion => Version.ToString();

    protected void Bump() => Version++;

    public void EnsureRowVersion(string? rowVersion)
    {
        if (rowVersion != RowVersion) throw FacilityDomainException.Conflict();
    }
}

/// <summary>متادیتای فایل؛ محتوا در فضای ذخیره‌سازی (Minio) با StorageKey.</summary>
public class StoredFile
{
    public long Id { get; private set; }
    public string FileName { get; private set; } = null!;
    public string ContentType { get; private set; } = null!;
    public long Size { get; private set; }
    public string StorageKey { get; private set; } = null!;
    public DateTime UploadedAt { get; private set; }
    public string UploadedBy { get; private set; } = null!;

    private StoredFile() { }

    public StoredFile(string fileName, string contentType, long size, string storageKey, DateTime uploadedAt, string uploadedBy)
    {
        FileName = fileName;
        ContentType = contentType;
        Size = size;
        StorageKey = storageKey;
        UploadedAt = uploadedAt;
        UploadedBy = uploadedBy;
    }
}

/// <summary>فهرست‌های داینامیک اطلاعات پایه (دلایل لغو، رد، نوع مستند، ...).</summary>
public class Reason
{
    public int Id { get; private set; }
    public ReasonType Type { get; private set; }
    public string Title { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;
    public int SortOrder { get; private set; }

    private Reason() { }

    public Reason(ReasonType type, string title, int sortOrder)
    {
        Type = type;
        Rename(title);
        SortOrder = sortOrder;
    }

    public void Rename(string title)
    {
        title = (title ?? "").Trim();
        if (title.Length is < 3 or > 100) throw new FacilityDomainException("عنوان دلیل باید ۳ تا ۱۰۰ حرف باشد.");
        Title = title;
    }

    public void Update(string title, bool isActive, int sortOrder)
    {
        Rename(title);
        IsActive = isActive;
        SortOrder = sortOrder;
    }

    /// <summary>حذف نرم: رکوردهای قدیمی که این دلیل را دارند سالم می‌مانند.</summary>
    public void Deactivate() => IsActive = false;
}

/// <summary>گزارش تغییرات (US-A4): هر ثبت، ویرایش، لغو، حذف و تصمیم با کاربر، زمان و مقدار قبلی/جدید.</summary>
public class ChangeLog
{
    public long Id { get; private set; }
    public DateTime At { get; private set; }
    public int UserId { get; private set; }
    public Registrar User { get; private set; } = null!;
    public ChangeLogCategory Category { get; private set; }
    public string Action { get; private set; } = null!;
    public string Details { get; private set; } = null!;
    public string? Before { get; private set; }
    public string? After { get; private set; }
    public long? CompanyId { get; private set; }
    public Company? Company { get; private set; }
    public string? BranchCode { get; private set; }

    /// <summary>نوع عملیات قابل بازگردانی (⚠ Q16): balances، personnel-delete. null = غیرقابل بازگردانی.</summary>
    public string? RestoreKind { get; private set; }
    public string? RestorePayload { get; private set; }
    public DateTime? RestoredAt { get; private set; }

    private ChangeLog() { }

    public ChangeLog(DateTime at, Registrar user, ChangeLogCategory category, string action, string details,
        string? before, string? after, Company? company, string? restoreKind = null, string? restorePayload = null)
    {
        At = at;
        UserId = user.PanelUserId;
        User = user;
        Category = category;
        Action = action;
        Details = details.Length > 2000 ? details[..2000] : details;
        Before = before;
        After = after;
        Company = company;
        BranchCode = company?.BranchCode;
        RestoreKind = restoreKind;
        RestorePayload = restorePayload;
    }

    public bool CanRestore => RestoreKind != null && RestoredAt == null;

    public void MarkRestored(DateTime at)
    {
        if (!CanRestore) throw new FacilityDomainException("این عملیات قابل بازگردانی نیست.");
        RestoredAt = at;
    }
}
