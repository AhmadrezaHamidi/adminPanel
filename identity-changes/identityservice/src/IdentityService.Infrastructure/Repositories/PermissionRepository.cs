using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using IdentityService.Infrastructure.Contexts;   // ⚠ namespace واقعی ApplicationDBContext
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories;

/// <summary>[AdminPanel] کاتالوگ مجوز = ردیف‌های PanelMenu با PermissionKey.</summary>
public sealed class PermissionRepository(ApplicationDBContext context) : IPermissionRepository
{
    private IQueryable<PanelMenuEntity> Catalog => context.Set<PanelMenuEntity>().Where(m => m.PermissionKey != null);

    public Task<PanelMenuEntity?> GetForUpdateAsync(int panelMenuId, CancellationToken cancellationToken) =>
        Catalog.FirstOrDefaultAsync(m => m.Id == panelMenuId, cancellationToken);

    public async Task<IReadOnlyList<PanelMenuEntity>> GetByIdsAsync(IReadOnlyCollection<int> panelMenuIds, CancellationToken cancellationToken)
    {
        if (panelMenuIds.Count == 0) return [];
        return await Catalog.Where(m => panelMenuIds.Contains(m.Id)).ToListAsync(cancellationToken);
    }
}

public sealed class PanelSecurityAuditRepository(ApplicationDBContext context) : IPanelSecurityAuditRepository
{
    public async Task AddAsync(PanelSecurityAuditLogEntity entry, CancellationToken cancellationToken) =>
        await context.Set<PanelSecurityAuditLogEntity>().AddAsync(entry, cancellationToken);
}
