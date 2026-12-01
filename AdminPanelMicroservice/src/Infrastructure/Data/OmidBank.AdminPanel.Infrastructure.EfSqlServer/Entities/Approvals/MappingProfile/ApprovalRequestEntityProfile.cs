using OmidBank.AdminPanel.Core.Domain.Approvals;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Entities.Approvals.MappingProfile;

public static class ApprovalRequestEntityProfile
{
    public static ApprovalRequest ToDomain(ApprovalRequestEntity entity) =>
        ApprovalRequest.Reconstitute(
            entity.Id,
            entity.BusinessId,
            entity.Operation,
            entity.TargetId,
            entity.Payload,
            entity.RequestedBy,
            entity.RequestedAt,
            entity.ExpiresAt,
            (EApprovalStatus)entity.Status,
            entity.DecidedBy,
            entity.DecidedAt,
            entity.DecisionReason,
            entity.AppliedAt,
            entity.CreatedAt,
            entity.ModifiedAt);

    public static ApprovalRequestEntity ToEntity(ApprovalRequest model)
    {
        var entity = new ApprovalRequestEntity { Id = model.Id, BusinessId = model.BusinessId };
        Apply(entity, model);
        return entity;
    }

    public static void Apply(ApprovalRequestEntity entity, ApprovalRequest model)
    {
        entity.BusinessId = model.BusinessId;
        entity.Operation = model.Operation;
        entity.TargetId = model.TargetId;
        entity.Payload = model.Payload;
        entity.RequestedBy = model.RequestedBy;
        entity.RequestedAt = model.RequestedAt;
        entity.ExpiresAt = model.ExpiresAt;
        entity.Status = (int)model.Status;
        entity.DecidedBy = model.DecidedBy;
        entity.DecidedAt = model.DecidedAt;
        entity.DecisionReason = model.DecisionReason;
        entity.AppliedAt = model.AppliedAt;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;
    }
}
