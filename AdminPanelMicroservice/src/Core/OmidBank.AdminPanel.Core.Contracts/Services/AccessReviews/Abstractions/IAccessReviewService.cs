using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.AccessReviews.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.AccessReviews.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;

namespace OmidBank.AdminPanel.Core.Contracts.Services.AccessReviews.Abstractions;

public interface IAccessReviewService
{
    Task<Result<AccessReviewResponse>> Open(OpenAccessReviewRequest request, CancellationToken ct);

    Task<Result<AccessReviewResponse>> Confirm(AccessReviewDecisionRequest request, CancellationToken ct);

    Task<Result<AccessReviewResponse>> Revoke(AccessReviewDecisionRequest request, CancellationToken ct);

    /// <summary>Closes the review now: pending items are revoked and every revoked membership is removed.</summary>
    Task<Result<AccessReviewResponse>> Close(Guid id, CancellationToken ct);

    Task<Result<AccessReviewResponse>> Get(Guid id, CancellationToken ct);

    Task<Result<PagedResponse<AccessReviewResponse>>> List(AccessReviewListRequest request, CancellationToken ct);

    /// <summary>For the job: closes the reviews whose deadline passed; returns how many closed.</summary>
    Task<int> CloseDueAsync(CancellationToken ct);
}
