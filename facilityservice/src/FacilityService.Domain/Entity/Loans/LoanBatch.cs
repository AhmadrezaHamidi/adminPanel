using FacilityService.Domain.Events.Loans;

namespace FacilityService.Domain.Entity.Loans;

/// <summary>
/// یک «ثبت» تخصیص وام: چند درخواست هم‌طرح که با هم ثبت شدند (US-D3). هر درخواست به‌ازای یک نفر است.
/// جریان هر درخواست: در انتظار مدیر شرکت ← در انتظار اعتبارات ← [در انتظار شعبهٔ دیجیتال] ← تأییدشده ← مرحلهٔ پس از تأیید.
/// </summary>
public class LoanBatch : AggregateRoot
{
    public long Id { get; private set; }
    public long CompanyId { get; private set; }
    public int PlanId { get; private set; }
    public AllocationMode Mode { get; private set; }
    public DateOnly BaseDate { get; private set; }
    public string? Description { get; private set; }
    public Registrar Registrar { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public List<LoanRequest> Requests { get; private set; } = [];

    private LoanBatch() { }

    public LoanBatch(long companyId, string branchCode, int planId, AllocationMode mode, DateOnly baseDate, string? description, Registrar by, DateTime at)
    {
        CompanyId = companyId;
        BranchCode = branchCode;
        PlanId = planId;
        Mode = mode;
        BaseDate = baseDate;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Registrar = by;
        CreatedAt = at;
    }

    public string BranchCode { get; private set; } = null!;

    /// <summary>
    /// کلید Idempotency ثبت (هدر Idempotency-Key) به شکل «شناسهٔ کاربر:کلید»؛ تکرار همان کلید در همان شرکت ثبت جدید نمی‌سازد.
    /// خالی یعنی ثبت بدون کلید (رفتار قبلی).
    /// </summary>
    public string? IdempotencyKey { get; private set; }

    /// <summary>اثر انگشت (SHA-256) محتوای درخواستِ ثبت‌شده با کلید؛ برای رد استفادهٔ مجدد کلید با محتوای دیگر.</summary>
    public string? IdempotencyHash { get; private set; }

    public void UseIdempotency(string key, string hash)
    {
        IdempotencyKey = key;
        IdempotencyHash = hash;
    }

    public LoanRequest Add(long personnelId, long amount, int paymentOrder, Registrar by, DateTime at)
    {
        var r = LoanRequest.Create(this, personnelId, amount, paymentOrder, by, at);
        Requests.Add(r);
        return r;
    }

    /// <summary>پایان ثبت اولیه: یک رویداد برای کل دسته (نه یکی برای هر نفر).</summary>
    public void Submit(Registrar by, DateTime at)
    {
        var active = Requests.Where(r => r.Status != LoanRequestStatus.Cancelled).ToList();
        Raise(new LoanBatchSubmitted(CompanyId, PlanId, active.Count, active.Sum(r => r.Amount), by, at));
    }

    /// <summary>US-D4: افزودن فرد به دستهٔ موجود (برخلاف Add در ثبت اولیه، رویداد جدا دارد).</summary>
    public LoanRequest AddMember(long personnelId, long amount, int paymentOrder, Registrar by, DateTime at)
    {
        var r = Add(personnelId, amount, paymentOrder, by, at);
        Raise(new LoanBatchMemberAdded(Id, CompanyId, personnelId, amount, by, at));
        return r;
    }

    /// <summary>US-D4: افزودن فرد فقط تا وقتی که درخواستی از این ثبت هنوز به تأیید اعتبارات نرسیده.</summary>
    public bool AcceptsNewMembers => Requests.Any(r => r.Status is LoanRequestStatus.PendingManager or LoanRequestStatus.PendingCredit);
}
