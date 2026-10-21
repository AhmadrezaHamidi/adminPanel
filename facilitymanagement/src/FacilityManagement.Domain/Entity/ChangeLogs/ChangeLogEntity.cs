namespace FacilityManagement.Domain.Entity;

/// <summary>گزارش تغییرات (US-A4): هر ثبت، ویرایش، لغو، حذف و تصمیم با کاربر، زمان و مقدار قبلی/جدید.</summary>
public partial class ChangeLogEntity
{
    public long Id { get; set; }

    public DateTime At { get; set; }

    public int UserId { get; set; }

    public Registrar User { get; set; } = null!;

    public ChangeLogCategory Category { get; set; }

    public string Action { get; set; } = null!;

    public string Details { get; set; } = null!;

    public string? Before { get; set; }

    public string? After { get; set; }

    public long? CompanyId { get; set; }

    public string? BranchCode { get; set; }

    /// <summary>نوع عملیات قابل بازگردانی (RestoreKinds)؛ null = غیرقابل بازگردانی.</summary>
    public string? RestoreKind { get; set; }

    public string? RestorePayload { get; set; }

    public DateTime? RestoredAt { get; set; }

    /// <summary>هنوز قابل بازگردانی است؟ ستون نیست.</summary>
    public bool CanRestore => RestoreKind != null && RestoredAt == null;

    public virtual CompanyEntity? Company { get; set; }
}
