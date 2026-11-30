using OmidBank.IdentityAdmin.Core.Contracts.DAL.SecurityEvents;
using OmidBank.IdentityAdmin.Core.Domain.SecurityEvents;
using OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Entities.SecurityEvents.MappingProfile;

namespace OmidBank.IdentityAdmin.Infrastructure.EfSqlServer.Repositories.SecurityEvents;

/// <summary>Insert only (pentest LOG-03).</summary>
public class SecurityEventsCommandRepository(AppDbContext dbContext) : ISecurityEventsCommandRepository
{
    public async Task InsertAsync(SecurityEvent securityEvent, CancellationToken ct = default) =>
        await dbContext.SecurityEvent.AddAsync(SecurityEventEntityProfile.ToEntity(securityEvent), ct);
}
