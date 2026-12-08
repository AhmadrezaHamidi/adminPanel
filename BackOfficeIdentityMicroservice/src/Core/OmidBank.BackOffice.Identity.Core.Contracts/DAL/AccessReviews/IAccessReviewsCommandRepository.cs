using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.AccessReviews;

public interface IAccessReviewsCommandRepository
{
    Task<AccessReview?> RetrieveAsync(Guid businessId, CancellationToken ct = default);

    Task InsertAsync(AccessReview review, CancellationToken ct = default);

    Task UpdateAsync(AccessReview review, CancellationToken ct = default);

    /// <summary>Open reviews whose deadline is at or before <paramref name="now"/> (for the closing job).</summary>
    Task<IReadOnlyList<AccessReview>> RetrieveOpenDueAsync(DateTime now, int take, CancellationToken ct = default);

    /// <summary>The snapshot a new review starts from: every (active user, role) membership valid at <paramref name="now"/>.</summary>
    Task<IReadOnlyList<(Guid PanelUserId, Guid RoleId)>> RetrieveActiveMembershipsAsync(DateTime now, CancellationToken ct = default);

    Task<(IReadOnlyList<AccessReview> Items, int Total)> ListAsync(EAccessReviewStatus? status, int skip, int take,
        CancellationToken ct = default);
}
