using OmidBank.Common.Requests;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Request;

public record SubmitApprovalRequest : BaseRequest
{
    public string Operation { get; set; } = null!;

    public Guid? TargetId { get; set; }

    /// <summary>داده عملیات (JSON). رمز یا داده محرمانه در آن نگذارید؛ ذخیره می‌شود.</summary>
    public string? Payload { get; set; }
}
