using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.AccessReviews.MappingProfile;

public static class AccessReviewEntityProfile
{
    public static AccessReview ToDomain(AccessReviewEntity entity) =>
        AccessReview.Reconstitute(
            entity.Id,
            entity.BusinessId,
            entity.Title,
            entity.OpenedAt,
            entity.Deadline,
            (EAccessReviewStatus)entity.Status,
            entity.OpenedBy,
            entity.ClosedAt,
            entity.Items.Select(item => AccessReviewItem.Reconstitute(item.Id, item.PanelUserId, item.RoleId,
                (EAccessReviewDecision)item.Decision, item.DecidedBy, item.DecidedAt, item.AutoRevoked)),
            entity.CreatedAt,
            entity.ModifiedAt);

    public static AccessReviewEntity ToEntity(AccessReview model)
    {
        var entity = new AccessReviewEntity { Id = model.Id, BusinessId = model.BusinessId };
        Apply(entity, model);
        return entity;
    }

    /// <summary>The item list is fixed when the review opens; only the decisions change afterwards.</summary>
    public static void Apply(AccessReviewEntity entity, AccessReview model)
    {
        entity.BusinessId = model.BusinessId;
        entity.Title = model.Title;
        entity.OpenedAt = model.Period.From;
        entity.Deadline = model.Period.Until!.Value;
        entity.Status = (int)model.Status;
        entity.OpenedBy = model.OpenedBy;
        entity.ClosedAt = model.ClosedAt;
        entity.CreatedAt = model.CreatedAt;
        entity.ModifiedAt = model.ModifiedAt;

        foreach (var item in model.Items)
        {
            var row = entity.Items.Find(r => r.PanelUserId == item.PanelUserId && r.RoleId == item.RoleId);
            if (row is null)
            {
                row = new AccessReviewItemEntity { PanelUserId = item.PanelUserId, RoleId = item.RoleId };
                entity.Items.Add(row);
            }

            row.Decision = (int)item.Decision;
            row.DecidedBy = item.DecidedBy;
            row.DecidedAt = item.DecidedAt;
            row.AutoRevoked = item.AutoRevoked;
        }
    }
}
