using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;

namespace OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelSessions;

public interface IPanelSessionsCommandRepository
{
    Task<PanelSession?> RetrieveByTokenAsync(TokenHash tokenHash, CancellationToken ct = default);

    Task<IReadOnlyList<PanelSession>> RetrieveActiveAsync(Guid panelUserId, DateTime now, CancellationToken ct = default);

    /// <summary>Active sessions of every member of the role (a role's permissions changed).</summary>
    Task<IReadOnlyList<PanelSession>> RetrieveActiveOfRoleAsync(Guid roleId, DateTime now, CancellationToken ct = default);

    Task InsertAsync(PanelSession session, CancellationToken ct = default);

    Task UpdateAsync(IReadOnlyCollection<PanelSession> sessions, CancellationToken ct = default);
}
