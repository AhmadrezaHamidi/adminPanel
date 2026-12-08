using OmidBank.AdminPanel.Core.Contracts.DAL.PanelSessions;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Domain.PanelSessions;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;
using OmidBank.AdminPanel.Core.Domain.SecurityEvents;
using OmidBank.AdminPanel.Core.DomainService.PanelSessions;

namespace OmidBank.AdminPanel.Core.ApplicationService.Services.PanelSessions;

public sealed class PanelSessionRevoker(
    IPanelSessionsCommandRepository sessions,
    IPanelSessionPolicy sessionPolicy,
    ISecurityEventLog securityLog) : IPanelSessionRevoker
{
    public async Task<int> EndAllAsync(PanelUser user, ESessionEndReason reason, DateTime now, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(user);

        var ended = sessionPolicy.EndAll(await sessions.RetrieveActiveAsync(user.BusinessId, now, ct), reason, now);
        if (ended.Count == 0)
            return 0;

        await sessions.UpdateAsync(ended, ct);
        await securityLog.AddAsync(ESecurityEventType.SessionRevoked, true, user.BusinessId, user.UserName.Value,
            $"{reason}: {ended.Count} session(s)", ct);
        return ended.Count;
    }
}
