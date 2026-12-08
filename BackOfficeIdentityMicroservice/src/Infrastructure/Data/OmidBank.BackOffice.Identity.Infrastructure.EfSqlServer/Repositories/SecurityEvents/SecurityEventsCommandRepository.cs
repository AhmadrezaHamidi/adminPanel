using OmidBank.AdminPanel.Core.Contracts.DAL.SecurityEvents;
using OmidBank.AdminPanel.Core.Domain.SecurityEvents;
using OmidBank.AdminPanel.Infrastructure.EfSqlServer.Entities.SecurityEvents.MappingProfile;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Repositories.SecurityEvents;

/// <summary>Insert only (pentest LOG-03).</summary>
public class SecurityEventsCommandRepository(AppDbContext dbContext) : ISecurityEventsCommandRepository
{
    public async Task InsertAsync(SecurityEvent securityEvent, CancellationToken ct = default) =>
        await dbContext.SecurityEvent.AddAsync(SecurityEventEntityProfile.ToEntity(securityEvent), ct);
}
