namespace FacilityManagement.Domain.Entity;

/// <summary>قاعدهٔ فرایندی ۵: تاریخ تصمیم، تصمیم‌گیرنده، وضعیت قبلی و جدید.</summary>
public partial class LoanRequestHistoryEntity
{
    public long Id { get; set; }

    public long RequestId { get; set; }

    public LoanRequestStatus? From { get; set; }

    public LoanRequestStatus To { get; set; }

    public PostApprovalStage? Stage { get; set; }

    public string? Reason { get; set; }

    public string? Description { get; set; }

    public Registrar By { get; set; } = null!;

    public DateTime At { get; set; }
}
