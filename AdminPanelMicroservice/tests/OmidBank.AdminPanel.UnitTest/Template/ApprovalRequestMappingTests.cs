using OmidBank.AdminPanel.Core.Domain.Approvals;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Entities.Approvals.MappingProfile;
using OmidBank.AdminPanel.UnitTest.TestData;

namespace OmidBank.AdminPanel.UnitTest.Template;

/// <summary>Template: Entity ↔ Domain round-trip, so no column is lost on save or load.</summary>
public class ApprovalRequestMappingTests
{
    [Fact]
    public void a_pending_request_survives_a_round_trip()
    {
        var model = ApprovalRequest.Submit("panel-user.reset-password", Guid.NewGuid(), "{\"a\":1}", Guid.NewGuid(), TimeSpan.FromDays(2), Make.Now);

        var back = ApprovalRequestEntityProfile.ToDomain(ApprovalRequestEntityProfile.ToEntity(model));

        back.Should().BeEquivalentTo(model);
    }

    [Fact]
    public void a_decided_and_applied_request_survives_a_round_trip()
    {
        var model = ApprovalRequest.Submit("panel-user.reset-password", Guid.NewGuid(), null, Guid.NewGuid(), TimeSpan.FromDays(2), Make.Now);
        model.Approve(Guid.NewGuid(), Make.Now.AddHours(1));
        model.MarkApplied(Make.Now.AddHours(1));

        var entity = ApprovalRequestEntityProfile.ToEntity(model);
        var back = ApprovalRequestEntityProfile.ToDomain(entity);

        entity.Status.Should().Be((int)EApprovalStatus.Applied);
        back.Should().BeEquivalentTo(model);
    }

    [Fact]
    public void apply_updates_a_tracked_entity_in_place()
    {
        var model = ApprovalRequest.Submit("x.y", null, null, Guid.NewGuid(), TimeSpan.FromDays(2), Make.Now);
        var entity = ApprovalRequestEntityProfile.ToEntity(model);
        model.Reject(Guid.NewGuid(), "no", Make.Now.AddMinutes(5));

        ApprovalRequestEntityProfile.Apply(entity, model);

        entity.Status.Should().Be((int)EApprovalStatus.Rejected);
        entity.DecisionReason.Should().Be("no");
        entity.DecidedAt.Should().Be(Make.Now.AddMinutes(5));
    }
}
