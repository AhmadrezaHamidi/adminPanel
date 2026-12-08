using OmidBank.BackOffice.Identity.Core.Contracts.DAL.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.SecurityEvents.MappingProfile;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.SecurityEvents;

/// <summary>Insert only (pentest LOG-03).</summary>
public class SecurityEventsCommandRepository(AppDbContext dbContext) : ISecurityEventsCommandRepository
{
    public async Task InsertAsync(SecurityEvent securityEvent, CancellationToken ct = default) =>
        await dbContext.SecurityEvent.AddAsync(SecurityEventEntityProfile.ToEntity(securityEvent), ct);
}
