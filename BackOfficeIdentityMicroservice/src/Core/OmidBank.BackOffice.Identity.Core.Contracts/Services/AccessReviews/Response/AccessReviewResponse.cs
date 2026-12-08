using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.AccessReviews.Response;

public sealed class AccessReviewResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = null!;
    public DateTime OpenedAt { get; set; }
    public DateTime Deadline { get; set; }
    public EAccessReviewStatus Status { get; set; }
    public Guid OpenedBy { get; set; }
    public DateTime? ClosedAt { get; set; }
    public IReadOnlyList<AccessReviewItemModel> Items { get; set; } = [];

    public static AccessReviewResponse From(AccessReview model) => new()
    {
        Id = model.BusinessId,
        Title = model.Title,
        OpenedAt = model.Period.From,
        Deadline = model.Period.Until!.Value,
        Status = model.Status,
        OpenedBy = model.OpenedBy,
        ClosedAt = model.ClosedAt,
        Items = model.Items.Select(item => new AccessReviewItemModel
        {
            PanelUserId = item.PanelUserId,
            RoleId = item.RoleId,
            Decision = item.Decision,
            DecidedBy = item.DecidedBy,
            DecidedAt = item.DecidedAt,
            AutoRevoked = item.AutoRevoked
        }).ToList()
    };
}

public sealed class AccessReviewItemModel
{
    public Guid PanelUserId { get; set; }
    public Guid RoleId { get; set; }
    public EAccessReviewDecision Decision { get; set; }
    public Guid? DecidedBy { get; set; }
    public DateTime? DecidedAt { get; set; }
    public bool AutoRevoked { get; set; }
}
