using OmidBank.AdminPanel.Core.Domain.Approvals;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Response;

public sealed class ApprovalResponse
{
    public Guid Id { get; set; }
    public string Operation { get; set; } = null!;
    public Guid? TargetId { get; set; }
    public string? Payload { get; set; }
    public EApprovalStatus Status { get; set; }
    public Guid RequestedBy { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public Guid? DecidedBy { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? DecisionReason { get; set; }
    public DateTime? AppliedAt { get; set; }

    /// <summary>خروجی یک‌باره handler (مثلاً رمز موقت)، فقط در پاسخ Approve؛ ذخیره نمی‌شود.</summary>
    public string? Output { get; set; }

    public static ApprovalResponse From(ApprovalRequest model, string? output = null) => new()
    {
        Id = model.BusinessId,
        Operation = model.Operation,
        TargetId = model.TargetId,
        Payload = model.Payload,
        Status = model.Status,
        RequestedBy = model.RequestedBy,
        RequestedAt = model.RequestedAt,
        ExpiresAt = model.ExpiresAt,
        DecidedBy = model.DecidedBy,
        DecidedAt = model.DecidedAt,
        DecisionReason = model.DecisionReason,
        AppliedAt = model.AppliedAt,
        Output = output,
    };
}
