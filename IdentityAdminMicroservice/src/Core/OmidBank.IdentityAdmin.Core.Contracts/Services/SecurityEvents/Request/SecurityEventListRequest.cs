using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Request;
using OmidBank.IdentityAdmin.Core.Domain.SecurityEvents;

namespace OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Request;

public record SecurityEventListRequest : PagedRequest
{
    public ESecurityEventType? Type { get; set; }

    public bool? Success { get; set; }

    public Guid? PanelUserId { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }
}
