using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Approvals;

public sealed record SubmitApprovalCommand(SubmitApprovalRequest Request) : IRequest<Result<ApprovalResponse>>;

public sealed record ApproveApprovalCommand(Guid Id) : IRequest<Result<ApprovalResponse>>;

public sealed record RejectApprovalCommand(ApprovalDecisionRequest Request) : IRequest<Result<ApprovalResponse>>;

public sealed record CancelApprovalCommand(Guid Id) : IRequest<Result<ApprovalResponse>>;

public sealed record GetApprovalQuery(Guid Id) : IRequest<Result<ApprovalResponse>>;

public sealed record ListApprovalsQuery(ApprovalListRequest Request) : IRequest<Result<PagedResponse<ApprovalResponse>>>;
