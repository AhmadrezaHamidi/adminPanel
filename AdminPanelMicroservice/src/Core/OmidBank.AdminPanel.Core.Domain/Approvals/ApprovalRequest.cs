using OmidBank.AdminPanel.Core.Domain.Approvals.Exceptions;
using OmidBank.AdminPanel.Core.Domain.Common;

namespace OmidBank.AdminPanel.Core.Domain.Approvals;

/// <summary>
/// Template: تأیید دو مرحله‌ای عمومی (Maker-Checker). هر عملیات حساس (ساخت کاربر، دادن نقش ادمین، ریست رمز، تغییر
/// دسترسی نقش، ...) به‌جای اجرای مستقیم یک درخواست می‌سازد؛ نفر دوم تأیید یا رد می‌کند و لایه Application بعد از
/// تأیید عملیات را اجرا و <see cref="MarkApplied"/> را صدا می‌زند. خود عملیات با <see cref="Operation"/> (مثلاً
/// <c>panel-user.reset-password</c>) و <see cref="Payload"/> (JSON) مشخص می‌شود، پس این کلاس به هیچ Aggregate دیگری وابسته نیست.
/// <para>
/// قواعد: درخواست‌دهنده نمی‌تواند خودش تأیید یا رد کند؛ رد علت می‌خواهد؛ فقط درخواست‌دهنده لغو می‌کند؛ بعد از
/// <see cref="ExpiresAt"/> تصمیمی گرفته نمی‌شود؛ انتقال‌ها با <see cref="StateMachine{TState}"/> کنترل می‌شوند.
/// </para>
/// </summary>
public class ApprovalRequest : AggregateRoot<long>
{
    public const int OperationMaxLength = 100;
    public const int PayloadMaxLength = 4000;
    public const int ReasonMaxLength = 500;

    private static readonly StateMachine<EApprovalStatus> Machine = new StateMachine<EApprovalStatus>()
        .Allow(EApprovalStatus.Pending, EApprovalStatus.Approved, EApprovalStatus.Rejected, EApprovalStatus.Cancelled,
            EApprovalStatus.Expired)
        .Allow(EApprovalStatus.Approved, EApprovalStatus.Applied);

    /// <summary>کلید عملیات، مثل <c>panel-user.reset-password</c>.</summary>
    public string Operation { get; private set; } = default!;

    /// <summary>BusinessId چیزی که تغییر می‌کند (کاربر، نقش، ...)؛ برای ساختن چیز جدید <c>null</c>.</summary>
    public Guid? TargetId { get; private set; }

    /// <summary>ورودی عملیات به شکل JSON؛ رمز یا توکن نباید در آن باشد.</summary>
    public string? Payload { get; private set; }

    public Guid RequestedBy { get; private set; }

    public DateTime RequestedAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public EApprovalStatus Status { get; private set; }

    /// <summary>کسی که تأیید یا رد کرد (یا درخواست‌دهنده برای لغو).</summary>
    public Guid? DecidedBy { get; private set; }

    public DateTime? DecidedAt { get; private set; }

    public string? DecisionReason { get; private set; }

    public DateTime? AppliedAt { get; private set; }

    private ApprovalRequest()
    {
    }

    public static ApprovalRequest Submit(string? operation, Guid? targetId, string? payload, Guid requestedBy,
        TimeSpan lifetime, DateTime now)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);
        var key = TextRules.Clean(operation);
        if (key is null || key.Length > OperationMaxLength)
            throw new ApprovalOperationInvalidException();
        var body = TextRules.Optional(payload, PayloadMaxLength, () => new ApprovalPayloadTooLongException());

        return new ApprovalRequest
        {
            Operation = key,
            TargetId = targetId,
            Payload = body,
            RequestedBy = BusinessIds.Require(requestedBy),
            RequestedAt = now,
            ExpiresAt = now.Add(lifetime),
            Status = EApprovalStatus.Pending,
            CreatedAt = now,
            ModifiedAt = now
        };
    }

    internal static ApprovalRequest Reconstitute(long id, Guid businessId, string operation, Guid? targetId,
        string? payload, Guid requestedBy, DateTime requestedAt, DateTime expiresAt, EApprovalStatus status,
        Guid? decidedBy, DateTime? decidedAt, string? decisionReason, DateTime? appliedAt, DateTime createdAt,
        DateTime modifiedAt) =>
        new()
        {
            Id = id,
            BusinessId = BusinessIds.Require(businessId),
            Operation = operation,
            TargetId = targetId,
            Payload = payload,
            RequestedBy = requestedBy,
            RequestedAt = requestedAt,
            ExpiresAt = expiresAt,
            Status = status,
            DecidedBy = decidedBy,
            DecidedAt = decidedAt,
            DecisionReason = decisionReason,
            AppliedAt = appliedAt,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };

    public bool IsPending => Status == EApprovalStatus.Pending;

    /// <summary>نفر دوم تأیید می‌کند؛ درخواست‌دهنده نمی‌تواند (<see cref="SelfApprovalException"/>).</summary>
    public void Approve(Guid approverId, DateTime now)
    {
        EnsureDecidable(approverId, now);
        Move(EApprovalStatus.Approved, now);
        DecidedBy = approverId;
        DecidedAt = now;
    }

    /// <summary>نفر دوم رد می‌کند؛ علت لازم است.</summary>
    public void Reject(Guid approverId, string? reason, DateTime now)
    {
        var why = TextRules.Clean(reason) ?? throw new ApprovalReasonRequiredException();
        if (why.Length > ReasonMaxLength)
            why = why[..ReasonMaxLength];
        EnsureDecidable(approverId, now);
        Move(EApprovalStatus.Rejected, now);
        DecidedBy = approverId;
        DecidedAt = now;
        DecisionReason = why;
    }

    /// <summary>فقط درخواست‌دهنده، و فقط پیش از تصمیم.</summary>
    public void Cancel(Guid userId, DateTime now)
    {
        if (userId != RequestedBy)
            throw new ApprovalRequesterOnlyException();

        Move(EApprovalStatus.Cancelled, now);
        DecidedBy = userId;
        DecidedAt = now;
    }

    /// <summary>لایه Application بعد از اجرای عملیات تأییدشده صدا می‌زند.</summary>
    public void MarkApplied(DateTime now)
    {
        Move(EApprovalStatus.Applied, now);
        AppliedAt = now;
    }

    /// <summary>برای job دوره‌ای: درخواست معلقِ منقضی را می‌بندد. <c>true</c> یعنی همین الان منقضی شد.</summary>
    public bool ExpireIfDue(DateTime now)
    {
        if (!IsPending || now < ExpiresAt)
            return false;

        Move(EApprovalStatus.Expired, now);
        return true;
    }

    private void EnsureDecidable(Guid approverId, DateTime now)
    {
        if (IsPending && now >= ExpiresAt)
            throw new ApprovalExpiredException();
        if (approverId == RequestedBy)
            throw new SelfApprovalException();
    }

    private void Move(EApprovalStatus to, DateTime now)
    {
        Machine.EnsureCanMove(Status, to);
        Status = to;
        ModifiedAt = now;
    }
}
