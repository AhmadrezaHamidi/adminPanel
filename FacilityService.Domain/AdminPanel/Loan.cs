namespace FacilityService.Domain.AdminPanel;

/// <summary>
/// یک «ثبت» تخصیص وام: چند درخواست هم‌طرح که با هم ثبت شدند (US-D3). هر درخواست به‌ازای یک نفر است.
/// جریان هر درخواست: در انتظار مدیر شرکت ← در انتظار اعتبارات ← [در انتظار شعبهٔ دیجیتال] ← تأییدشده ← مرحلهٔ پس از تأیید.
/// </summary>
public class LoanBatch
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

    public LoanRequest Add(long personnelId, long amount, int paymentOrder, Registrar by, DateTime at)
    {
        var r = LoanRequest.Create(this, personnelId, amount, paymentOrder, by, at);
        Requests.Add(r);
        return r;
    }

    /// <summary>US-D4: افزودن فرد فقط تا وقتی که درخواستی از این ثبت هنوز به تأیید اعتبارات نرسیده.</summary>
    public bool AcceptsNewMembers => Requests.Any(r => r.Status is LoanRequestStatus.PendingManager or LoanRequestStatus.PendingCredit);
}

public class LoanRequest : VersionedEntity
{
    public const long MinAmount = 10_000_000;
    public const long MaxAmount = 4_000_000_000;

    public long Id { get; private set; }
    public long BatchId { get; private set; }
    public long CompanyId { get; private set; }

    /// <summary>کد شعبهٔ شرکت (کپی؛ شعبهٔ شرکت عوض نمی‌شود) تا فیلتر دامنهٔ شعبه بدون Join روی لیست‌ها اعمال شود.</summary>
    public string BranchCode { get; private set; } = null!;

    public long PersonnelId { get; private set; }
    public int PlanId { get; private set; }
    public long Amount { get; private set; }
    public int PaymentOrder { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public LoanRequestStatus Status { get; private set; } = LoanRequestStatus.PendingManager;
    public PostApprovalStage? PostStage { get; private set; }
    public string? Description { get; private set; }
    public Registrar Registrar { get; private set; } = null!;
    public List<LoanRequestHistory> History { get; private set; } = [];
    public List<LoanRequestDocument> Documents { get; private set; } = [];

    private LoanRequest() { }

    internal static LoanRequest Create(LoanBatch batch, long personnelId, long amount, int paymentOrder, Registrar by, DateTime at)
    {
        if (amount is < MinAmount or > MaxAmount)
            throw new FacilityDomainException("مبلغ وام باید بین ۱۰٬۰۰۰٬۰۰۰ و ۴٬۰۰۰٬۰۰۰٬۰۰۰ ریال باشد.");
        if (paymentOrder is < 1 or > 9_999) throw new FacilityDomainException("ترتیب پرداخت باید بین ۱ تا ۹۹۹۹ باشد.");
        var r = new LoanRequest
        {
            CompanyId = batch.CompanyId,
            BranchCode = batch.BranchCode,
            PersonnelId = personnelId,
            PlanId = batch.PlanId,
            Amount = amount,
            PaymentOrder = paymentOrder,
            CreatedAt = at,
            Registrar = by,
            Description = batch.Description,
        };
        r.History.Add(new LoanRequestHistory(null, LoanRequestStatus.PendingManager, null, null, null, by, at));
        return r;
    }

    /// <summary>درخواست باز (در جریان تأیید) — برای یک نفر دو درخواست باز مجاز نیست.</summary>
    public static readonly LoanRequestStatus[] OpenStatuses =
        [LoanRequestStatus.PendingManager, LoanRequestStatus.PendingCredit, LoanRequestStatus.PendingDigital];

    /// <summary>وضعیت‌هایی که مبلغشان از اعتبار طرح کم نمی‌شود (ردشده و لغوشده).</summary>
    public static readonly LoanRequestStatus[] ReleasedStatuses =
        [LoanRequestStatus.RejectedByManager, LoanRequestStatus.RejectedByCredit, LoanRequestStatus.RejectedByDigital, LoanRequestStatus.Cancelled];

    public static LoanRequestStatus PendingStatusOf(ApprovalStage stage) => stage switch
    {
        ApprovalStage.Manager => LoanRequestStatus.PendingManager,
        ApprovalStage.Credit => LoanRequestStatus.PendingCredit,
        _ => LoanRequestStatus.PendingDigital,
    };

    /// <summary>
    /// تصمیم یک مرحله (قاعدهٔ فرایندی ۵: تاریخ تصمیم، تصمیم‌گیرنده، وضعیت قبلی و جدید در تاریخچه).
    /// false یعنی درخواست در این مرحله نیست (در تصمیم گروهی Skipped می‌شود).
    /// </summary>
    public bool TryDecide(ApprovalStage stage, bool approve, bool digitalApprovalEnabled, string? reasonTitle, string? description,
        Registrar by, DateTime at)
    {
        if (Status != PendingStatusOf(stage)) return false;
        var to = (stage, approve) switch
        {
            (ApprovalStage.Manager, true) => LoanRequestStatus.PendingCredit,
            (ApprovalStage.Manager, false) => LoanRequestStatus.RejectedByManager,
            (ApprovalStage.Credit, true) => digitalApprovalEnabled ? LoanRequestStatus.PendingDigital : LoanRequestStatus.Approved,
            (ApprovalStage.Credit, false) => LoanRequestStatus.RejectedByCredit,
            (_, true) => LoanRequestStatus.Approved,
            _ => LoanRequestStatus.RejectedByDigital,
        };
        Transition(to, null, reasonTitle, description, by, at);
        if (!approve) Description = string.Join(" — ", new[] { reasonTitle, description }.Where(s => !string.IsNullOrWhiteSpace(s)));
        return true;
    }

    /// <summary>US-D5: لغو تا قبل از تصمیم تأیید اعتبارات؛ دلیل از فهرست (قاعدهٔ ۸) + توضیح.</summary>
    public void Cancel(Reason reason, string description, Registrar by, DateTime at)
    {
        if (Status is not (LoanRequestStatus.PendingManager or LoanRequestStatus.PendingCredit))
            throw new FacilityDomainException("پس از تصمیم تأیید اعتبارات، لغو درخواست ممکن نیست.");
        if (reason.Type != ReasonType.LoanCancel || !reason.IsActive) throw new FacilityDomainException("انتخاب دلیل لغو الزامی است.");
        description = (description ?? "").Trim();
        if (description.Length is < 5 or > 1000) throw new FacilityDomainException("درج توضیحات لغو (۵ تا ۱۰۰۰ حرف) الزامی است.");
        Transition(LoanRequestStatus.Cancelled, null, reason.Title, description, by, at);
        Description = $"{reason.Title} — {description}";
    }

    /// <summary>US-D4: حذف فرد از ثبت، فقط قبل از هر تصمیم.</summary>
    public void RemoveFromBatch(Registrar by, DateTime at)
    {
        if (Status != LoanRequestStatus.PendingManager) throw new FacilityDomainException("فقط قبل از هر تصمیمی می‌توان فرد را از درخواست حذف کرد.");
        Transition(LoanRequestStatus.Cancelled, null, null, "حذف از درخواست", by, at);
    }

    /// <summary>مرحلهٔ پس از تأیید (نمونهٔ پنل). «عدم اعطای غیرحضوری» دلیل لازم دارد.</summary>
    public void SetPostStage(PostApprovalStage stage, Reason? reason, string? description, Registrar by, DateTime at)
    {
        if (Status != LoanRequestStatus.Approved) throw new FacilityDomainException("مرحلهٔ پس از تأیید فقط برای درخواست تأییدشده است.");
        if (!Enum.IsDefined(stage)) throw new FacilityDomainException("مرحله نامعتبر است.");
        if (stage == PostApprovalStage.RemoteGrantDenied && (reason is null || reason.Type != ReasonType.RemoteGrantDenied))
            throw new FacilityDomainException("برای «عدم اعطای تسهیلات غیرحضوری» انتخاب دلیل الزامی است.");
        PostStage = stage;
        History.Add(new LoanRequestHistory(Status, Status, stage, reason?.Title, description, by, at));
        if (stage == PostApprovalStage.RemoteGrantDenied)
            Description = string.Join(" — ", new[] { reason!.Title, description }.Where(s => !string.IsNullOrWhiteSpace(s)));
        Bump();
    }

    public void AttachDocument(StoredFile file) => Documents.Add(new LoanRequestDocument(file));

    private void Transition(LoanRequestStatus to, PostApprovalStage? stage, string? reason, string? description, Registrar by, DateTime at)
    {
        History.Add(new LoanRequestHistory(Status, to, stage, reason, description, by, at));
        Status = to;
        DecidedAt = at;
        Bump();
    }
}

public class LoanRequestHistory
{
    public long Id { get; private set; }
    public long RequestId { get; private set; }
    public LoanRequestStatus? From { get; private set; }
    public LoanRequestStatus To { get; private set; }
    public PostApprovalStage? Stage { get; private set; }
    public string? Reason { get; private set; }
    public string? Description { get; private set; }
    public Registrar By { get; private set; } = null!;
    public DateTime At { get; private set; }

    private LoanRequestHistory() { }

    public LoanRequestHistory(LoanRequestStatus? from, LoanRequestStatus to, PostApprovalStage? stage, string? reason, string? description, Registrar by, DateTime at)
    {
        From = from;
        To = to;
        Stage = stage;
        Reason = reason;
        Description = description;
        By = by;
        At = at;
    }
}

/// <summary>پیوست تصمیم (مصوبه) روی درخواست.</summary>
public class LoanRequestDocument
{
    public long RequestId { get; private set; }
    public long FileId { get; private set; }
    public StoredFile File { get; private set; } = null!;

    private LoanRequestDocument() { }

    public LoanRequestDocument(StoredFile file) => File = file;
}
