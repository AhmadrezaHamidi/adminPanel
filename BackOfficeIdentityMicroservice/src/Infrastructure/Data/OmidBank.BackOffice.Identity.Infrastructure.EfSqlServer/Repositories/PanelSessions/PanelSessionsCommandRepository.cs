using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelSessions.MappingProfile;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.PanelSessions;

public class PanelSessionsCommandRepository(AppDbContext dbContext, AggregateTracker tracker) : IPanelSessionsCommandRepository
{
    public async Task<PanelSession?> RetrieveByTokenAsync(TokenHash tokenHash, CancellationToken ct = default)
    {
        var entity = await dbContext.PanelSession.FirstOrDefaultAsync(m => m.TokenHash == tokenHash.Value, ct);
        return entity is null ? null : PanelSessionEntityProfile.ToDomain(entity);
    }

    public async Task<IReadOnlyList<PanelSession>> RetrieveActiveAsync(Guid panelUserId, DateTime now, CancellationToken ct = default)
    {
        var entities = await dbContext.PanelSession
            .Where(m => m.PanelUserId == panelUserId && m.Status == (int)EPanelSessionStatus.Active && m.ExpiresAt > now)
            .ToListAsync(ct);
        return entities.Select(PanelSessionEntityProfile.ToDomain).ToList();
    }

    public async Task<IReadOnlyList<PanelSession>> RetrieveActiveOfRoleAsync(Guid roleId, DateTime now, CancellationToken ct = default)
    {
        var members = dbContext.PanelUser.Where(u => u.Roles.Any(r => r.RoleId == roleId)).Select(u => u.BusinessId);
        var entities = await dbContext.PanelSession
            .Where(m => members.Contains(m.PanelUserId) && m.Status == (int)EPanelSessionStatus.Active && m.ExpiresAt > now)
            .ToListAsync(ct);
        return entities.Select(PanelSessionEntityProfile.ToDomain).ToList();
    }

    public async Task InsertAsync(PanelSession session, CancellationToken ct = default) =>
        await dbContext.PanelSession.AddAsync(PanelSessionEntityProfile.ToEntity(session), ct);

    public async Task UpdateAsync(IReadOnlyCollection<PanelSession> sessions, CancellationToken ct = default)
    {
        var ids = sessions.Select(session => session.BusinessId).ToList();
        var entities = await dbContext.PanelSession.Where(m => ids.Contains(m.BusinessId)).ToListAsync(ct);
        foreach (var entity in entities)
            PanelSessionEntityProfile.Apply(entity, sessions.Single(session => session.BusinessId == entity.BusinessId));
        foreach (var session in sessions)
            tracker.Track(session);
    }
}
