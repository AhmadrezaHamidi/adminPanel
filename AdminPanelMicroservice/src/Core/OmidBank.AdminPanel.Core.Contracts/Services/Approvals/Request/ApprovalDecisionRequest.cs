using OmidBank.Common.Requests;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Request;

public record ApprovalDecisionRequest : BaseRequest
{
    public Guid Id { get; set; }

    public string? Reason { get; set; }
}
