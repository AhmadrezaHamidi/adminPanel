using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.Common.Text;

namespace OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;

/// <summary>
/// Template: periodic access review (certification). A review opens with a snapshot of (user, role) memberships and
/// a deadline (<see cref="Period"/>). Reviewers <see cref="Confirm"/> or <see cref="Revoke"/> each one; nobody
/// decides on their own access. <see cref="Close"/> revokes every item still pending ("no answer = no access"), and
/// the application then removes the revoked memberships. QA F-03: the opener's own items stay pending (and their
/// access stays): the opener could not decide on them, so closing must not lock the reviewer out.
/// </summary>
public class AccessReview : AggregateRoot<long>
{
    public const int TitleMaxLength = 200;

    private static readonly StateMachine<EAccessReviewStatus> Machine = new StateMachine<EAccessReviewStatus>()
        .Allow(EAccessReviewStatus.Open, EAccessReviewStatus.Closed);

    private readonly List<AccessReviewItem> _items = [];

    public string Title { get; private set; } = default!;

    /// <summary>From = opened, Until = deadline.</summary>
    public ValidityPeriod Period { get; private set; } = default!;

    public EAccessReviewStatus Status { get; private set; }

    public Guid OpenedBy { get; private set; }

    public DateTime? ClosedAt { get; private set; }

    public IReadOnlyCollection<AccessReviewItem> Items => _items;

    public IEnumerable<AccessReviewItem> RevokedItems => _items.Where(item => item.Decision == EAccessReviewDecision.Revoked);

    public static AccessReview Open(string? title, IEnumerable<(Guid PanelUserId, Guid RoleId)> memberships, Guid openedBy,
        TimeSpan duration, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(memberships);
        var name = TextRules.Clean(title);
        if (name is null || name.Length > TitleMaxLength)
            throw new AccessReviewTitleInvalidException();

        var review = new AccessReview
        {
            Title = name,
            Period = ValidityPeriod.For(now, duration),
            Status = EAccessReviewStatus.Open,
            OpenedBy = BusinessIds.Require(openedBy),
            CreatedAt = now,
            ModifiedAt = now
        };
        review._items.AddRange(memberships.Distinct().Select(m => AccessReviewItem.Of(m.PanelUserId, m.RoleId)));
        if (review._items.Count == 0)
            throw new AccessReviewEmptyException();

        return review;
    }

    internal static AccessReview Reconstitute(long id, Guid businessId, string title, DateTime from, DateTime until,
        EAccessReviewStatus status, Guid openedBy, DateTime? closedAt, IEnumerable<AccessReviewItem> items,
        DateTime createdAt, DateTime modifiedAt)
    {
        var review = new AccessReview
        {
            Id = id,
            BusinessId = BusinessIds.Require(businessId),
            Title = title,
            Period = ValidityPeriod.Reconstitute(from, until),
            Status = status,
            OpenedBy = openedBy,
            ClosedAt = closedAt,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };
        review._items.AddRange(items);
        return review;
    }

    public bool IsOpen => Status == EAccessReviewStatus.Open;

    public void Confirm(Guid panelUserId, Guid roleId, Guid reviewerId, DateTime now) =>
        Decide(panelUserId, roleId, EAccessReviewDecision.Confirmed, reviewerId, now);

    public void Revoke(Guid panelUserId, Guid roleId, Guid reviewerId, DateTime now) =>
        Decide(panelUserId, roleId, EAccessReviewDecision.Revoked, reviewerId, now);

    /// <summary>
    /// Ends the review; every pending item is revoked automatically, except the opener's own (QA F-03), which nobody
    /// else was asked about. Returns <c>false</c> if already closed.
    /// </summary>
    public bool Close(DateTime now)
    {
        if (!IsOpen)
            return false;

        foreach (var item in _items.Where(item => item.Decision == EAccessReviewDecision.Pending && item.PanelUserId != OpenedBy))
            item.Decide(EAccessReviewDecision.Revoked, null, now);

        Machine.EnsureCanMove(Status, EAccessReviewStatus.Closed);
        Status = EAccessReviewStatus.Closed;
        ClosedAt = now;
        ModifiedAt = now;
        return true;
    }

    /// <summary>For the job: closes the review once its deadline passed.</summary>
    public bool CloseIfDue(DateTime now) => IsOpen && Period.HasEndedAt(now) && Close(now);

    private void Decide(Guid panelUserId, Guid roleId, EAccessReviewDecision decision, Guid reviewerId, DateTime now)
    {
        if (!IsOpen)
            throw new AccessReviewClosedException();
        if (BusinessIds.Require(reviewerId) == panelUserId)
            throw new AccessReviewSelfDecisionException();

        var item = _items.Find(i => i.PanelUserId == panelUserId && i.RoleId == roleId)
            ?? throw new AccessReviewItemNotFoundException();
        if (item.Decide(decision, reviewerId, now))
            ModifiedAt = now;
    }
}
