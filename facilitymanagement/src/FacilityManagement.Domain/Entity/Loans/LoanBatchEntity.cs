namespace FacilityManagement.Domain.Entity;

/// <summary>
/// یک «ثبت» تخصیص وام: چند درخواست هم‌طرح که با هم ثبت شدند (US-D3). هر درخواست به‌ازای یک نفر است.
/// جریان هر درخواست: در انتظار مدیر شرکت ← در انتظار اعتبارات ← تأییدشده ← مرحلهٔ پس از تأیید.
/// قاعده‌ها: Rules/Loans/LoanBatchRules.
/// </summary>
public partial class LoanBatchEntity : DomainEntity
{
    public long Id { get; set; }

    public long CompanyId { get; set; }

    public string BranchCode { get; set; } = null!;

    public int PlanId { get; set; }

    public AllocationMode Mode { get; set; }

    public DateOnly BaseDate { get; set; }

    public string? Description { get; set; }

    public Registrar Registrar { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    /// <summary>US-D4: افزودن فرد فقط تا وقتی که درخواستی از این ثبت هنوز به تأیید اعتبارات نرسیده؛ ستون نیست.</summary>
    public bool AcceptsNewMembers =>
        Requests.Any(r => r.Status == LoanRequestStatus.PendingManager || r.Status == LoanRequestStatus.PendingCredit);

    public virtual ICollection<LoanRequestEntity> Requests { get; set; } = new List<LoanRequestEntity>();
}
