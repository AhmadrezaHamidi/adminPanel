using OmidBank.AdminPanel.Core.Domain.Approvals;
using OmidBank.AdminPanel.Core.Domain.Approvals.Exceptions;
using OmidBank.AdminPanel.Core.Domain.Common.Exceptions;
using OmidBank.AdminPanel.UnitTest.TestData;

namespace OmidBank.AdminPanel.UnitTest.Template;

/// <summary>Template: generic Maker-Checker.</summary>
public class ApprovalRequestTests
{
    private static readonly Guid Maker = Guid.NewGuid();
    private static readonly Guid Checker = Guid.NewGuid();
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(48);

    private static ApprovalRequest Submitted() =>
        ApprovalRequest.Submit(" panel-user.reset-password ", Guid.NewGuid(), "{\"reason\":\"forgot\"}", Maker, Lifetime, Make.Now);

    [Fact]
    public void a_new_request_is_pending_until_its_deadline()
    {
        var request = Submitted();

        request.Status.Should().Be(EApprovalStatus.Pending);
        request.Operation.Should().Be("panel-user.reset-password");
        request.RequestedBy.Should().Be(Maker);
        request.ExpiresAt.Should().Be(Make.Now.Add(Lifetime));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void an_operation_is_required(string? operation)
    {
        var act = () => ApprovalRequest.Submit(operation, null, null, Maker, Lifetime, Make.Now);

        act.Should().Throw<ApprovalOperationInvalidException>();
    }

    [Fact]
    public void a_too_long_operation_or_payload_is_refused()
    {
        var longOperation = () => ApprovalRequest.Submit(new string('x', ApprovalRequest.OperationMaxLength + 1), null,
            null, Maker, Lifetime, Make.Now);
        var longPayload = () => ApprovalRequest.Submit("op", null, new string('x', ApprovalRequest.PayloadMaxLength + 1),
            Maker, Lifetime, Make.Now);

        longOperation.Should().Throw<ApprovalOperationInvalidException>();
        longPayload.Should().Throw<ApprovalPayloadTooLongException>();
    }

    [Fact]
    public void a_second_person_approves()
    {
        var request = Submitted();

        request.Approve(Checker, Make.Now.AddHours(1));

        request.Status.Should().Be(EApprovalStatus.Approved);
        request.DecidedBy.Should().Be(Checker);
        request.DecidedAt.Should().Be(Make.Now.AddHours(1));
    }

    [Fact]
    public void the_maker_cannot_approve_or_reject_their_own_request()
    {
        var request = Submitted();

        var approve = () => request.Approve(Maker, Make.Now);
        var reject = () => request.Reject(Maker, "no", Make.Now);

        approve.Should().Throw<SelfApprovalException>();
        reject.Should().Throw<SelfApprovalException>();
        request.Status.Should().Be(EApprovalStatus.Pending);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void a_rejection_needs_a_reason(string? reason)
    {
        var act = () => Submitted().Reject(Checker, reason, Make.Now);

        act.Should().Throw<ApprovalReasonRequiredException>();
    }

    [Fact]
    public void a_rejection_keeps_the_trimmed_reason()
    {
        var request = Submitted();

        request.Reject(Checker, "  مدرک ناقص است ", Make.Now);

        request.Status.Should().Be(EApprovalStatus.Rejected);
        request.DecisionReason.Should().Be("مدرک ناقص است");
    }

    [Fact]
    public void no_decision_after_the_deadline()
    {
        var request = Submitted();

        var act = () => request.Approve(Checker, Make.Now.Add(Lifetime));

        act.Should().Throw<ApprovalExpiredException>();
    }

    [Fact]
    public void expire_if_due_closes_only_a_late_pending_request()
    {
        var request = Submitted();

        request.ExpireIfDue(Make.Now.Add(Lifetime).AddTicks(-1)).Should().BeFalse();
        request.ExpireIfDue(Make.Now.Add(Lifetime)).Should().BeTrue();
        request.Status.Should().Be(EApprovalStatus.Expired);
        request.ExpireIfDue(Make.Now.Add(Lifetime).AddDays(1)).Should().BeFalse();
    }

    [Fact]
    public void only_the_maker_cancels_and_only_before_a_decision()
    {
        var request = Submitted();

        var byOther = () => request.Cancel(Checker, Make.Now);
        byOther.Should().Throw<ApprovalRequesterOnlyException>();

        request.Cancel(Maker, Make.Now);
        request.Status.Should().Be(EApprovalStatus.Cancelled);

        var approve = () => request.Approve(Checker, Make.Now);
        approve.Should().Throw<StateTransitionInvalidException>();
    }

    [Fact]
    public void an_approved_request_is_applied_once()
    {
        var request = Submitted();
        request.Approve(Checker, Make.Now);

        request.MarkApplied(Make.Now.AddMinutes(1));

        request.Status.Should().Be(EApprovalStatus.Applied);
        request.AppliedAt.Should().Be(Make.Now.AddMinutes(1));
        var again = () => request.MarkApplied(Make.Now.AddMinutes(2));
        again.Should().Throw<StateTransitionInvalidException>();
    }

    [Fact]
    public void a_pending_or_rejected_request_cannot_be_applied()
    {
        var pending = () => Submitted().MarkApplied(Make.Now);
        var rejected = Submitted();
        rejected.Reject(Checker, "no", Make.Now);
        var applyRejected = () => rejected.MarkApplied(Make.Now);

        pending.Should().Throw<StateTransitionInvalidException>();
        applyRejected.Should().Throw<StateTransitionInvalidException>();
    }
}
