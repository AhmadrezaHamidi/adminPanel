namespace FacilityManagement.Domain.Entity;

/// <summary>
/// پرسنل شرکت. چرخهٔ تأیید ندارد: هر فرد ثبت‌شده (تکی یا گروهی) مستقیم فعال (Approved) است.
/// وضعیت‌های PendingManager و Rejected فقط برای داده‌های قدیمی می‌مانند. قاعده‌ها: Rules/Employees/PersonnelRules.
/// </summary>
public partial class PersonnelEntity : VersionedEntity
{
    public long Id { get; set; }

    public long CompanyId { get; set; }

    public int Priority { get; set; }

    public string FullName { get; set; } = null!;

    public string NationalCode { get; set; } = null!;

    public string Mobile { get; set; } = null!;

    public string PersonnelCode { get; set; } = null!;

    public DateOnly HireDate { get; set; }

    public PersonnelStatus Status { get; set; } = PersonnelStatus.Approved;

    public string? RejectReason { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? DecidedAt { get; set; }

    public Registrar Registrar { get; set; } = null!;

    public long? ImportBatchId { get; set; }

    public string? DeleteDescription { get; set; }

    public long? DeleteFileId { get; set; }

    public virtual StoredFileEntity? DeleteFile { get; set; }

    public virtual ICollection<PersonnelHistoryEntity> History { get; set; } = new List<PersonnelHistoryEntity>();
}
