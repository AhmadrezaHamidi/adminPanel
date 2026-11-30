using OmidBank.IdentityAdmin.Core.Domain.PanelSessions;

namespace OmidBank.IdentityAdmin.Core.DomainService.PanelSessions;

/// <summary>The new session and the older ones it pushed out.</summary>
public sealed record SessionOpening(PanelSession Session, IReadOnlyList<PanelSession> Ended);
