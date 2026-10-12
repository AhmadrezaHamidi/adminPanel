using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using IdentityService.Infrastructure.DBContext;   // ⚠ namespace واقعی ApplicationDBContext
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories;

public sealed class PermissionRepository(ApplicationDBContext context) : IPermissionRepository
{
    public Task<PermissionEntity?> GetForUpdateAsync(int id, CancellationToken cancellationToken) =>
        context.Set<PermissionEntity>().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<IReadOnlyList<PermissionEntity>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0) return [];
        return await context.Set<PermissionEntity>().Where(p => ids.Contains(p.Id)).ToListAsync(cancellationToken);
    }
}

public sealed class PanelSecurityAuditRepository(ApplicationDBContext context) : IPanelSecurityAuditRepository
{
    public async Task AddAsync(PanelSecurityAuditLogEntity entry, CancellationToken cancellationToken) =>
        await context.Set<PanelSecurityAuditLogEntity>().AddAsync(entry, cancellationToken);
}
