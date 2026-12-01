using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Approvals;

/// <summary>همه پیام‌های MediatR ماژول تأیید؛ هرکدام فقط به <see cref="IApprovalService"/> می‌رسد.</summary>
public sealed class ApprovalCommandHandlers(IApprovalService service) :
    IRequestHandler<SubmitApprovalCommand, Result<ApprovalResponse>>,
    IRequestHandler<ApproveApprovalCommand, Result<ApprovalResponse>>,
    IRequestHandler<RejectApprovalCommand, Result<ApprovalResponse>>,
    IRequestHandler<CancelApprovalCommand, Result<ApprovalResponse>>,
    IRequestHandler<GetApprovalQuery, Result<ApprovalResponse>>,
    IRequestHandler<ListApprovalsQuery, Result<PagedResponse<ApprovalResponse>>>
{
    public Task<Result<ApprovalResponse>> Handle(SubmitApprovalCommand command, CancellationToken ct) => service.Submit(command.Request, ct);

    public Task<Result<ApprovalResponse>> Handle(ApproveApprovalCommand command, CancellationToken ct) => service.Approve(command.Id, ct);

    public Task<Result<ApprovalResponse>> Handle(RejectApprovalCommand command, CancellationToken ct) => service.Reject(command.Request, ct);

    public Task<Result<ApprovalResponse>> Handle(CancelApprovalCommand command, CancellationToken ct) => service.Cancel(command.Id, ct);

    public Task<Result<ApprovalResponse>> Handle(GetApprovalQuery query, CancellationToken ct) => service.Get(query.Id, ct);

    public Task<Result<PagedResponse<ApprovalResponse>>> Handle(ListApprovalsQuery query, CancellationToken ct) => service.List(query.Request, ct);
}
