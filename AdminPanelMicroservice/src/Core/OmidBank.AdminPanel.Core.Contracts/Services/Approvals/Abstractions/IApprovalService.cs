using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Abstractions;

public interface IApprovalService
{
    Task<Result<ApprovalResponse>> Submit(SubmitApprovalRequest request, CancellationToken ct);

    Task<Result<ApprovalResponse>> Approve(Guid id, CancellationToken ct);

    Task<Result<ApprovalResponse>> Reject(ApprovalDecisionRequest request, CancellationToken ct);

    Task<Result<ApprovalResponse>> Cancel(Guid id, CancellationToken ct);

    Task<Result<ApprovalResponse>> Get(Guid id, CancellationToken ct);

    Task<Result<PagedResponse<ApprovalResponse>>> List(ApprovalListRequest request, CancellationToken ct);
}
