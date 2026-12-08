using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;
using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.AccessReviews.MappingProfile;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>Template: periodic access review; no answer by the deadline means the access is revoked.</summary>
public class AccessReviewTests
{
    private static readonly Guid Reviewer = Guid.NewGuid();
    private static readonly Guid Alice = Guid.NewGuid();
    private static readonly Guid Bob = Guid.NewGuid();
    private static readonly Guid Admin = Guid.NewGuid();
    private static readonly Guid Auditor = Guid.NewGuid();
    private static readonly TimeSpan Duration = TimeSpan.FromDays(14);

    private static AccessReview Opened() =>
        AccessReview.Open(" بازبینی فصل پاییز ", [(Alice, Admin), (Alice, Auditor), (Bob, Admin), (Bob, Admin)], Reviewer,
            Duration, Make.Now);

    [Fact]
    public void a_review_opens_with_one_pending_item_per_membership()
    {
        var review = Opened();

        review.IsOpen.Should().BeTrue();
        review.Title.Should().Be("بازبینی فصل پاییز");
        review.Period.Until.Should().Be(Make.Now.Add(Duration));
        review.Items.Should().HaveCount(3).And.OnlyContain(item => item.Decision == EAccessReviewDecision.Pending);
    }

    [Fact]
    public void a_review_needs_a_title_memberships_and_a_deadline_after_now()
    {
        FluentActions.Invoking(() => AccessReview.Open(" ", [(Alice, Admin)], Reviewer, Duration, Make.Now))
            .Should().Throw<AccessReviewTitleInvalidException>();
        FluentActions.Invoking(() => AccessReview.Open("t", [], Reviewer, Duration, Make.Now))
            .Should().Throw<AccessReviewEmptyException>();
        FluentActions.Invoking(() => AccessReview.Open("t", [(Alice, Admin)], Reviewer, TimeSpan.Zero, Make.Now))
            .Should().Throw<ValidityPeriodInvalidException>();
    }

    [Fact]
    public void confirm_and_revoke_record_the_reviewer_and_can_be_changed_while_open()
    {
        var review = Opened();

        review.Confirm(Alice, Admin, Reviewer, Make.Now.AddDays(1));
        review.Revoke(Alice, Auditor, Reviewer, Make.Now.AddDays(1));
        review.Revoke(Alice, Admin, Reviewer, Make.Now.AddDays(2));

        var item = review.Items.Single(i => i.PanelUserId == Alice && i.RoleId == Admin);
        item.Decision.Should().Be(EAccessReviewDecision.Revoked);
        item.DecidedBy.Should().Be(Reviewer);
        item.DecidedAt.Should().Be(Make.Now.AddDays(2));
        item.AutoRevoked.Should().BeFalse();
    }

    [Fact]
    public void nobody_decides_on_their_own_access()
    {
        var review = Opened();

        var act = () => review.Confirm(Alice, Admin, Alice, Make.Now);

        act.Should().Throw<AccessReviewSelfDecisionException>();
    }

    [Fact]
    public void an_unknown_membership_cannot_be_decided()
    {
        var act = () => Opened().Confirm(Bob, Auditor, Reviewer, Make.Now);

        act.Should().Throw<AccessReviewItemNotFoundException>();
    }

    [Fact]
    public void close_revokes_every_pending_item_and_keeps_the_confirmed_ones()
    {
        var review = Opened();
        review.Confirm(Alice, Admin, Reviewer, Make.Now);

        review.Close(Make.Now.AddDays(3)).Should().BeTrue();

        review.Status.Should().Be(EAccessReviewStatus.Closed);
        review.ClosedAt.Should().Be(Make.Now.AddDays(3));
        review.RevokedItems.Select(i => (i.PanelUserId, i.RoleId)).Should().BeEquivalentTo(new[] { (Alice, Auditor), (Bob, Admin) });
        review.RevokedItems.Should().OnlyContain(i => i.AutoRevoked && i.DecidedBy == null);
    }

    [Fact]
    public void a_closed_review_takes_no_more_decisions_and_closes_once()
    {
        var review = Opened();
        review.Close(Make.Now);

        review.Close(Make.Now).Should().BeFalse();
        FluentActions.Invoking(() => review.Confirm(Bob, Admin, Reviewer, Make.Now))
            .Should().Throw<AccessReviewClosedException>();
    }

    [Fact]
    public void close_if_due_waits_for_the_deadline()
    {
        var review = Opened();

        review.CloseIfDue(Make.Now.Add(Duration).AddTicks(-1)).Should().BeFalse();
        review.CloseIfDue(Make.Now.Add(Duration)).Should().BeTrue();
        review.Status.Should().Be(EAccessReviewStatus.Closed);
    }

    [Fact]
    public void a_review_survives_the_ef_mapping_and_an_update_in_place()
    {
        var review = Opened();
        var entity = AccessReviewEntityProfile.ToEntity(review);

        AccessReviewEntityProfile.ToDomain(entity).Should().BeEquivalentTo(review);

        review.Confirm(Bob, Admin, Reviewer, Make.Now);
        review.Close(Make.Now.AddDays(1));
        AccessReviewEntityProfile.Apply(entity, review);

        entity.Items.Should().HaveCount(3);
        entity.Status.Should().Be((int)EAccessReviewStatus.Closed);
        entity.Items.Single(i => i.PanelUserId == Bob).Decision.Should().Be((int)EAccessReviewDecision.Confirmed);
        AccessReviewEntityProfile.ToDomain(entity).Should().BeEquivalentTo(review);
    }

    [Fact]
    public void closing_keeps_the_openers_own_items_pending_so_the_reviewer_is_not_locked_out()
    {
        // QA F-03 / ARV-08: the reviewer could not decide on their own access, so closing must not revoke it.
        var review = AccessReview.Open("t", [(Reviewer, Admin), (Alice, Admin)], Reviewer, Duration, Make.Now);

        review.Close(Make.Now.AddDays(1));

        review.Items.Single(i => i.PanelUserId == Reviewer).Decision.Should().Be(EAccessReviewDecision.Pending);
        review.Items.Single(i => i.PanelUserId == Alice).Decision.Should().Be(EAccessReviewDecision.Revoked);
        review.RevokedItems.Should().OnlyContain(i => i.PanelUserId != Reviewer);
    }
}
