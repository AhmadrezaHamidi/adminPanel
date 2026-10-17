using IdentityService.Domain.Entity;

namespace IdentityService.Domain.IRepositories;

public interface IPanelSecurityAuditRepository : IBaseRepository
{
    Task AddAsync(PanelSecurityAuditLogEntity entry, CancellationToken cancellationToken);
}
