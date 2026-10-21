namespace FacilityManagement.Domain.Entity;

/// <summary>درخواست وام یک نفر. قاعده‌ها (تصمیم، لغو، مرحلهٔ پس از تأیید): Rules/Loans/LoanRequestRules.</summary>
public partial class LoanRequestEntity : VersionedEntity
{
    public long Id { get; set; }

    public long BatchId { get; set; }

    public long CompanyId { get; set; }

    /// <summary>کد شعبهٔ شرکت (کپی؛ شعبهٔ شرکت عوض نمی‌شود) تا فیلتر دامنهٔ شعبه بدون Join روی لیست‌ها اعمال شود.</summary>
    public string BranchCode { get; set; } = null!;

    public long PersonnelId { get; set; }

    public int PlanId { get; set; }

    public long Amount { get; set; }

    public int PaymentOrder { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? DecidedAt { get; set; }

    public LoanRequestStatus Status { get; set; } = LoanRequestStatus.PendingManager;

    public PostApprovalStage? PostStage { get; set; }

    public string? Description { get; set; }

    public Registrar Registrar { get; set; } = null!;

    public virtual ICollection<LoanRequestHistoryEntity> History { get; set; } = new List<LoanRequestHistoryEntity>();

    public virtual ICollection<LoanRequestDocumentEntity> Documents { get; set; } = new List<LoanRequestDocumentEntity>();
}
