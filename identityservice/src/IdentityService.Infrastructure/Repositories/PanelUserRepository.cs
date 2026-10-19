using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using IdentityService.Infrastructure.Contexts; // ⚠ namespace واقعی ApplicationDBContext
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories;

/// <summary>[AdminPanel] نوشتن کاربر پنل و بارگذاری داده‌های لازم برای محاسبهٔ مجوز.</summary>
public sealed class PanelUserRepository(ApplicationDBContext context) : IPanelUserRepository
{
    private DbSet<PanelUserEntity> Users => context.Set<PanelUserEntity>();

    public Task<PanelUserEntity?> GetWithPermissionsAsync(int panelUserId, CancellationToken cancellationToken) =>
        WithPermissions(Users.AsNoTracking()).FirstOrDefaultAsync(u => u.Id == panelUserId, cancellationToken);

    public Task<PanelUserEntity?> GetForUpdateAsync(int panelUserId, CancellationToken cancellationToken) =>
        WithPermissions(Users).FirstOrDefaultAsync(u => u.Id == panelUserId, cancellationToken);

    public Task<bool> UserNameExistsAsync(string userName, int? excludeId, CancellationToken cancellationToken)
    {
        var normalized = userName.Trim().ToLowerInvariant();
        return Users.AnyAsync(u => u.UserName == normalized && (excludeId == null || u.Id != excludeId), cancellationToken);
    }

    public Task<bool> UserCodeExistsAsync(string userCode, int? excludeId, CancellationToken cancellationToken)
    {
        var code = userCode.Trim();
        return Users.AnyAsync(u => u.UserCode == code && (excludeId == null || u.Id != excludeId), cancellationToken);
    }

    public async Task<IReadOnlyList<int>> GetUserIdsByRoleAsync(int roleId, CancellationToken cancellationToken) =>
        await context.Set<PanelUserRoleEntity>().AsNoTracking()
            .Where(r => r.RoleId == roleId)
            .Select(r => r.PanelUserId)
            .Distinct()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<int>> GetUserIdsByMenuAsync(int panelMenuId, CancellationToken cancellationToken)
    {
        var viaRoles = context.Set<PanelUserRoleEntity>()
            .Where(ur => ur.Role.RolePanelMenus.Any(rm => rm.PanelMenuId == panelMenuId))
            .Select(ur => ur.PanelUserId);
        var viaOverrides = context.Set<PanelUserMenuEntity>()
            .Where(p => p.PanelMenuId == panelMenuId)
            .Select(p => p.PanelUserId);
        return await viaRoles.Union(viaOverrides).ToListAsync(cancellationToken);
    }

    public async Task<int> CountActiveGlobalHoldersAsync(string permissionKey, int? excludeUserId, CancellationToken cancellationToken,
        int? withoutRoleId = null)
    {
        // نامزدها با SQL، تصمیم نهایی با همان EffectivePermissions (تا قاعده دو جا نوشته نشود)
        var key = permissionKey.Trim().ToLowerInvariant();
        var candidates = await WithPermissions(Users.AsNoTracking())
            .Where(u => u.IsActive && (excludeUserId == null || u.Id != excludeUserId))
            .Where(u => u.PanelUserRoles.Any(ur => ur.Role.RolePanelMenus.Any(rm => rm.PanelMenu.PermissionKey == key)) ||
                        u.PanelUserMenus.Any(o => o.Effect == PermissionEffect.Allow && o.PanelMenu.PermissionKey == key))
            .ToListAsync(cancellationToken);
        return candidates.Count(u => EffectivePermissions.Build(u, asIfActive: false, withoutRoleId).Can(key, ResourceScope.None));
    }

    public async Task AddAsync(PanelUserEntity user, CancellationToken cancellationToken) =>
        await Users.AddAsync(user, cancellationToken);

    private static IQueryable<PanelUserEntity> WithPermissions(IQueryable<PanelUserEntity> query) =>
        query
            .AsSplitQuery()
            .Include(u => u.PanelUserRoles)
                .ThenInclude(r => r.Role)
                    .ThenInclude(r => r.RolePanelMenus)
                        .ThenInclude(rm => rm.PanelMenu)
            .Include(u => u.PanelUserMenus)
                .ThenInclude(p => p.PanelMenu);
}
