using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.AccessReviews.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.AccessReviews.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.AccessReviews.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.AccessReviews;

public sealed record OpenAccessReviewCommand(OpenAccessReviewRequest Request) : IRequest<Result<AccessReviewResponse>>;

public sealed record ConfirmAccessReviewItemCommand(AccessReviewDecisionRequest Request) : IRequest<Result<AccessReviewResponse>>;

public sealed record RevokeAccessReviewItemCommand(AccessReviewDecisionRequest Request) : IRequest<Result<AccessReviewResponse>>;

public sealed record CloseAccessReviewCommand(Guid Id) : IRequest<Result<AccessReviewResponse>>;

public sealed record GetAccessReviewQuery(Guid Id) : IRequest<Result<AccessReviewResponse>>;

public sealed record ListAccessReviewsQuery(AccessReviewListRequest Request) : IRequest<Result<PagedResponse<AccessReviewResponse>>>;

/// <summary>Every MediatR message of the access review module; each goes straight to <see cref="IAccessReviewService"/>.</summary>
public sealed class AccessReviewCommandHandlers(IAccessReviewService service) :
    IRequestHandler<OpenAccessReviewCommand, Result<AccessReviewResponse>>,
    IRequestHandler<ConfirmAccessReviewItemCommand, Result<AccessReviewResponse>>,
    IRequestHandler<RevokeAccessReviewItemCommand, Result<AccessReviewResponse>>,
    IRequestHandler<CloseAccessReviewCommand, Result<AccessReviewResponse>>,
    IRequestHandler<GetAccessReviewQuery, Result<AccessReviewResponse>>,
    IRequestHandler<ListAccessReviewsQuery, Result<PagedResponse<AccessReviewResponse>>>
{
    public Task<Result<AccessReviewResponse>> Handle(OpenAccessReviewCommand command, CancellationToken ct) => service.Open(command.Request, ct);

    public Task<Result<AccessReviewResponse>> Handle(ConfirmAccessReviewItemCommand command, CancellationToken ct) => service.Confirm(command.Request, ct);

    public Task<Result<AccessReviewResponse>> Handle(RevokeAccessReviewItemCommand command, CancellationToken ct) => service.Revoke(command.Request, ct);

    public Task<Result<AccessReviewResponse>> Handle(CloseAccessReviewCommand command, CancellationToken ct) => service.Close(command.Id, ct);

    public Task<Result<AccessReviewResponse>> Handle(GetAccessReviewQuery query, CancellationToken ct) => service.Get(query.Id, ct);

    public Task<Result<PagedResponse<AccessReviewResponse>>> Handle(ListAccessReviewsQuery query, CancellationToken ct) => service.List(query.Request, ct);
}
