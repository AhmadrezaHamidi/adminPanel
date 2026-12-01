using OmidBank.Common.Requests;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Request;
using OmidBank.AdminPanel.Core.Domain.AccessReviews;

namespace OmidBank.AdminPanel.Core.Contracts.Services.AccessReviews.Request;

public record OpenAccessReviewRequest : BaseRequest
{
    public string Title { get; set; } = null!;

    /// <summary>مهلت بازبینی به روز؛ بعد از آن موارد بی‌تصمیم خودکار لغو می‌شوند.</summary>
    public int DurationDays { get; set; } = 14;
}

public record AccessReviewDecisionRequest : BaseRequest
{
    public Guid Id { get; set; }

    public Guid PanelUserId { get; set; }

    public Guid RoleId { get; set; }
}

public record AccessReviewListRequest : PagedRequest
{
    public EAccessReviewStatus? Status { get; set; }
}
