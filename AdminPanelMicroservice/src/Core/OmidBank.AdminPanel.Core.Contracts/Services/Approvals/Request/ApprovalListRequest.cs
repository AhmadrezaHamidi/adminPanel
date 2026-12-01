using OmidBank.AdminPanel.Core.Contracts.Services.Common.Request;
using OmidBank.AdminPanel.Core.Domain.Approvals;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Request;

public record ApprovalListRequest : PagedRequest
{
    public EApprovalStatus? Status { get; set; }
}
