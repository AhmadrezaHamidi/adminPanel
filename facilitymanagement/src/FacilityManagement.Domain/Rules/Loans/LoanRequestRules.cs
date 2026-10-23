using FacilityManagement.Domain.Events.Loans;

namespace FacilityManagement.Domain.Rules;

/// <summary>
/// قاعده‌های درخواست وام (LoanRequestEntity): مبلغ، تصمیم هر مرحله، لغو، حذف از ثبت و مرحلهٔ پس از تأیید.
/// جریان: مدیر شرکت ← اعتبارات ← تأییدشده (مرحلهٔ شعبهٔ دیجیتال حذف شد).
/// </summary>
public static class LoanRequestRules
{
    public const long MinAmount = 10_000_000;
    public const long MaxAmount = 4_000_000_000;

    /// <summary>درخواست باز (در جریان تأیید) — برای یک نفر دو درخواست باز مجاز نیست.</summary>
    public static readonly LoanRequestStatus[] OpenStatuses =
        { LoanRequestStatus.PendingManager, LoanRequestStatus.PendingCredit, LoanRequestStatus.PendingDigital };

    /// <summary>وضعیت‌هایی که مبلغشان از اعتبار طرح کم نمی‌شود (ردشده و لغوشده).</summary>
    public static readonly LoanRequestStatus[] ReleasedStatuses =
    {
        LoanRequestStatus.RejectedByManager, LoanRequestStatus.RejectedByCredit, LoanRequestStatus.RejectedByDigital, LoanRequestStatus.Cancelled,
    };

    public static LoanRequestStatus PendingStatusOf(ApprovalStage stage) => stage switch
    {
        ApprovalStage.Manager => LoanRequestStatus.PendingManager,
        ApprovalStage.Credit => LoanRequestStatus.PendingCredit,
        _ => throw new FacilityDomainException("مرحلهٔ تأیید نامعتبر است."),
    };

    /// <summary>فقط از LoanBatchRules.AddRequest: درخواست همیشه داخل یک ثبت ساخته می‌شود.</summary>
    internal static LoanRequestEntity Create(LoanBatchEntity batch, long personnelId, long amount, int paymentOrder, Registrar by, DateTime at)
    {
        if (amount is < MinAmount or > MaxAmount)
            throw new FacilityDomainException("مبلغ وام باید بین ۱۰٬۰۰۰٬۰۰۰ و ۴٬۰۰۰٬۰۰۰٬۰۰۰ ریال باشد.");
        if (paymentOrder is < 1 or > 9_999) throw new FacilityDomainException("ترتیب پرداخت باید بین ۱ تا ۹۹۹۹ باشد.");
        var request = new LoanRequestEntity
        {
            CompanyId = batch.CompanyId,
            BranchCode = batch.BranchCode,
            PersonnelId = personnelId,
            PlanId = batch.PlanId,
            Amount = amount,
            PaymentOrder = paymentOrder,
            CreatedAt = at,
            Status = LoanRequestStatus.PendingManager,
            Registrar = by,
            Description = batch.Description,
        };
        request.History.Add(NewHistory(null, LoanRequestStatus.PendingManager, null, null, null, by, at));
        return request;
    }

    /// <summary>
    /// تصمیم یک مرحله (قاعدهٔ فرایندی ۵: تاریخ تصمیم، تصمیم‌گیرنده، وضعیت قبلی و جدید در تاریخچه).
    /// false یعنی درخواست در این مرحله نیست (در تصمیم گروهی Skipped می‌شود).
    /// </summary>
    public static bool TryDecide(this LoanRequestEntity request, ApprovalStage stage, bool approve, string? reasonTitle, string? description,
        Registrar by, DateTime at, bool raiseEvent = true)
    {
        if (request.Status != PendingStatusOf(stage)) return false;
        var from = request.Status;
        LoanRequestStatus to;
        if (stage == ApprovalStage.Manager) to = approve ? LoanRequestStatus.PendingCredit : LoanRequestStatus.RejectedByManager;
        else to = approve ? LoanRequestStatus.Approved : LoanRequestStatus.RejectedByCredit;
        Transition(request, to, null, reasonTitle, description, by, at);
        if (!approve) request.Description = string.Join(" — ", new[] { reasonTitle, description }.Where(s => !string.IsNullOrWhiteSpace(s)));
        if (raiseEvent) request.Raise(new LoanRequestStageDecided(request.Id, request.CompanyId, stage, approve, from, request.Status, reasonTitle, by, at));
        return true;
    }

    /// <summary>US-D5: لغو تا قبل از تصمیم تأیید اعتبارات؛ دلیل از فهرست (قاعدهٔ ۸) + توضیح.</summary>
    public static void Cancel(this LoanRequestEntity request, ReasonEntity reason, string description, Registrar by, DateTime at)
    {
        if (request.Status is not (LoanRequestStatus.PendingManager or LoanRequestStatus.PendingCredit))
            throw new FacilityDomainException("پس از تصمیم تأیید اعتبارات، لغو درخواست ممکن نیست.");
        if (reason.Type != ReasonType.LoanCancel || !reason.IsActive) throw new FacilityDomainException("انتخاب دلیل لغو الزامی است.");
        description = (description ?? "").Trim();
        if (description.Length is < 5 or > 1000) throw new FacilityDomainException("درج توضیحات لغو (۵ تا ۱۰۰۰ حرف) الزامی است.");
        var from = request.Status;
        Transition(request, LoanRequestStatus.Cancelled, null, reason.Title, description, by, at);
        request.Description = $"{reason.Title} — {description}";
        request.Raise(new LoanRequestCancelled(request.Id, request.CompanyId, from, reason.Title, by, at));
    }

    /// <summary>US-D4: حذف فرد از ثبت «قبل از تأیید اعتبارات» (در انتظار مدیر شرکت یا در انتظار اعتبارات).</summary>
    public static void RemoveFromBatch(this LoanRequestEntity request, Registrar by, DateTime at)
    {
        if (request.Status is not (LoanRequestStatus.PendingManager or LoanRequestStatus.PendingCredit))
            throw new FacilityDomainException("پس از تصمیم تأیید اعتبارات، حذف فرد از درخواست ممکن نیست.");
        var from = request.Status;
        Transition(request, LoanRequestStatus.Cancelled, null, null, "حذف از درخواست", by, at);
        request.Raise(new LoanRequestRemovedFromBatch(request.Id, request.CompanyId, from, by, at));
    }

    /// <summary>مرحلهٔ پس از تأیید (نمونهٔ پنل). «عدم اعطای غیرحضوری» دلیل لازم دارد.</summary>
    public static void SetPostStage(this LoanRequestEntity request, PostApprovalStage stage, ReasonEntity? reason, string? description, Registrar by, DateTime at,
        bool raiseEvent = true)
    {
        if (request.Status != LoanRequestStatus.Approved) throw new FacilityDomainException("مرحلهٔ پس از تأیید فقط برای درخواست تأییدشده است.");
        if (!Enum.IsDefined(stage)) throw new FacilityDomainException("مرحله نامعتبر است.");
        if (stage == PostApprovalStage.RemoteGrantDenied && (reason is null || reason.Type != ReasonType.RemoteGrantDenied))
            throw new FacilityDomainException("برای «عدم اعطای تسهیلات غیرحضوری» انتخاب دلیل الزامی است.");
        var fromStage = request.PostStage;
        request.PostStage = stage;
        request.History.Add(NewHistory(request.Status, request.Status, stage, reason?.Title, description, by, at));
        if (stage == PostApprovalStage.RemoteGrantDenied)
            request.Description = string.Join(" — ", new[] { reason!.Title, description }.Where(s => !string.IsNullOrWhiteSpace(s)));
        request.Bump();
        if (raiseEvent) request.Raise(new LoanPostStageChanged(request.Id, request.CompanyId, fromStage, stage, by, at));
    }

    public static void AttachDocument(this LoanRequestEntity request, StoredFileEntity file) =>
        request.Documents.Add(new LoanRequestDocumentEntity { File = file });

    private static void Transition(LoanRequestEntity request, LoanRequestStatus to, PostApprovalStage? stage, string? reason, string? description,
        Registrar by, DateTime at)
    {
        request.History.Add(NewHistory(request.Status, to, stage, reason, description, by, at));
        request.Status = to;
        request.DecidedAt = at;
        request.Bump();
    }

    private static LoanRequestHistoryEntity NewHistory(LoanRequestStatus? from, LoanRequestStatus to, PostApprovalStage? stage,
        string? reason, string? description, Registrar by, DateTime at) =>
        new LoanRequestHistoryEntity { From = from, To = to, Stage = stage, Reason = reason, Description = description, By = by, At = at };
}
