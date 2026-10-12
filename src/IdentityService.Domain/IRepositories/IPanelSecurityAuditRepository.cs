using IdentityService.Domain.Entity;

namespace IdentityService.Domain.IRepositories;

public interface IPanelSecurityAuditRepository
{
    Task AddAsync(PanelSecurityAuditLogEntity entry, CancellationToken cancellationToken);
}
