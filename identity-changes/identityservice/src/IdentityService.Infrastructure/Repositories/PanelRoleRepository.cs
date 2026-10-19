using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using IdentityService.Infrastructure.Contexts;   // ⚠ namespace واقعی ApplicationDBContext
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories;

/// <summary>[AdminPanel] نوشتن نقش/گروه؛ مجوزهای نقش همان RolePanelMenu است.</summary>
public sealed class PanelRoleRepository(ApplicationDBContext context) : IPanelRoleRepository
{
    private DbSet<RoleEntity> Roles => context.Set<RoleEntity>();

    public Task<RoleEntity?> GetForUpdateAsync(int id, int kind, CancellationToken cancellationToken) =>
        Roles
            .AsSplitQuery()
            .Include(r => r.RolePanelMenus).ThenInclude(rm => rm.PanelMenu)
            .Include(r => r.PanelUserRoles)
            .FirstOrDefaultAsync(r => r.Id == id && r.Kind == kind, cancellationToken);

    public async Task<IReadOnlyList<RoleEntity>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0) return [];
        return await Roles
            .AsSplitQuery()
            .Include(r => r.RolePanelMenus).ThenInclude(rm => rm.PanelMenu)
            .Where(r => ids.Contains(r.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> TitleExistsAsync(int kind, string title, int? excludeId, CancellationToken cancellationToken) =>
        Roles.AnyAsync(r => r.Kind == kind && r.Title == title && (excludeId == null || r.Id != excludeId), cancellationToken);

    public async Task AddAsync(RoleEntity role, CancellationToken cancellationToken) =>
        await Roles.AddAsync(role, cancellationToken);
}
