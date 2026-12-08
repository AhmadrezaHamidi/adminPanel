using OmidBank.BackOffice.Identity.Core.Domain.Common;

namespace OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;

/// <summary>One (user, role) membership under review and the reviewer's decision on it.</summary>
public class AccessReviewItem
{
    private static readonly StateMachine<EAccessReviewDecision> Machine = new StateMachine<EAccessReviewDecision>()
        .Allow(EAccessReviewDecision.Pending, EAccessReviewDecision.Confirmed, EAccessReviewDecision.Revoked)
        .Allow(EAccessReviewDecision.Confirmed, EAccessReviewDecision.Revoked)
        .Allow(EAccessReviewDecision.Revoked, EAccessReviewDecision.Confirmed);

    public long Id { get; private set; }

    public Guid PanelUserId { get; private set; }

    public Guid RoleId { get; private set; }

    public EAccessReviewDecision Decision { get; private set; }

    public Guid? DecidedBy { get; private set; }

    public DateTime? DecidedAt { get; private set; }

    /// <summary>Revoked by <see cref="AccessReview.Close"/> because nobody decided in time.</summary>
    public bool AutoRevoked { get; private set; }

    private AccessReviewItem()
    {
    }

    internal static AccessReviewItem Of(Guid panelUserId, Guid roleId) =>
        new()
        {
            PanelUserId = BusinessIds.Require(panelUserId),
            RoleId = BusinessIds.Require(roleId),
            Decision = EAccessReviewDecision.Pending
        };

    internal static AccessReviewItem Reconstitute(long id, Guid panelUserId, Guid roleId, EAccessReviewDecision decision,
        Guid? decidedBy, DateTime? decidedAt, bool autoRevoked) =>
        new()
        {
            Id = id,
            PanelUserId = panelUserId,
            RoleId = roleId,
            Decision = decision,
            DecidedBy = decidedBy,
            DecidedAt = decidedAt,
            AutoRevoked = autoRevoked
        };

    internal bool Decide(EAccessReviewDecision decision, Guid? reviewerId, DateTime now)
    {
        if (Decision == decision)
            return false;

        Machine.EnsureCanMove(Decision, decision);
        Decision = decision;
        DecidedBy = reviewerId;
        DecidedAt = now;
        AutoRevoked = reviewerId is null;
        return true;
    }
}
