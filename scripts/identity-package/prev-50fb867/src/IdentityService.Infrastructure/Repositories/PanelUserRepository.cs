using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using IdentityService.Infrastructure.Contexts; // ⚠ namespace واقعی ApplicationDBContext
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories;

// ⚠ متدهای فعلی کلاس خودت را نگه دار و این‌ها را کنارشان اضافه کن.
// SaveChanges اینجا صدا زده نمی‌شود؛ با IUnitOfWork در Handler.
public sealed class PanelUserRepository(ApplicationDBContext context) : IPanelUserRepository
{
    private const int MaxPageSize = 100;

    private DbSet<PanelUserEntity> Users => context.Set<PanelUserEntity>();

    // ── [RequirePermission] ─────────────────────────────────────────────

    public Task<PanelUserAccessState?> GetAccessStateAsync(int panelUserId, CancellationToken cancellationToken) =>
        Users.AsNoTracking()
            .Where(u => u.Id == panelUserId)
            .Select(u => new PanelUserAccessState(u.Id, u.UserName, u.IsActive, u.PermissionVersion))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<PanelUserEntity?> GetWithPermissionsAsync(int panelUserId, CancellationToken cancellationToken) =>
        WithPermissions(Users.AsNoTracking())
            .FirstOrDefaultAsync(u => u.Id == panelUserId, cancellationToken);

    // ── خواندن ───────────────────────────────────────────────────────────

    public Task<PanelUserEntity?> GetByIdAsync(int panelUserId, CancellationToken cancellationToken) =>
        Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == panelUserId, cancellationToken);

    public Task<PanelUserEntity?> GetForUpdateAsync(int panelUserId, CancellationToken cancellationToken) =>
        WithPermissions(Users).FirstOrDefaultAsync(u => u.Id == panelUserId, cancellationToken);

    public Task<PanelUserEntity?> GetByUserNameAsync(string userName, CancellationToken cancellationToken)
    {
        var normalized = NormalizeUserName(userName);
        return Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserName == normalized, cancellationToken);
    }

    public async Task<PagedResult<PanelUserListItem>> SearchAsync(PanelUserSearchFilter filter, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, MaxPageSize);

        var query = Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Term))
        {
            var term = filter.Term.Trim();
            query = query.Where(u =>
                u.UserName.Contains(term) ||
                (u.FullName != null && u.FullName.Contains(term)) ||
                (u.UserCode != null && u.UserCode.Contains(term)));
        }

        if (filter.IsActive is not null)
            query = query.Where(u => u.IsActive == filter.IsActive);

        if (filter.RoleId is not null)
            query = query.Where(u => u.PanelUserRoles.Any(r => r.RoleId == filter.RoleId));

        if (filter.ScopeType is not null)
            query = query.Where(u => u.PanelUserRoles.Any(r =>
                r.ScopeType == filter.ScopeType &&
                (filter.ScopeId == null || r.ScopeId == filter.ScopeId)));

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(u => u.CreationTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new PanelUserListItem(
                u.Id,
                u.UserName,
                u.FullName,
                u.UserCode,
                u.IsActive,
                u.CreationTime,
                u.LastLoginAt,
                u.PanelUserRoles
                    .Select(r => new PanelUserRoleItem(r.RoleId, r.Role.PersianTitle, r.ScopeType, r.ScopeId))
                    .ToList()))
            .ToListAsync(cancellationToken);

        return new PagedResult<PanelUserListItem>(items, total, page, pageSize);
    }

    // ── یکتایی ───────────────────────────────────────────────────────────

    public Task<bool> UserNameExistsAsync(string userName, int? excludeId, CancellationToken cancellationToken)
    {
        var normalized = NormalizeUserName(userName);
        return Users.AnyAsync(u => u.UserName == normalized && (excludeId == null || u.Id != excludeId), cancellationToken);
    }

    public Task<bool> UserCodeExistsAsync(string userCode, int? excludeId, CancellationToken cancellationToken)
    {
        var code = userCode.Trim();
        return Users.AnyAsync(u => u.UserCode == code && (excludeId == null || u.Id != excludeId), cancellationToken);
    }

    // ── ابطال نشست و حفاظت ───────────────────────────────────────────────

    public async Task<IReadOnlyList<int>> GetUserIdsByRoleAsync(int roleId, CancellationToken cancellationToken) =>
        await context.Set<PanelUserRoleEntity>()
            .AsNoTracking()
            .Where(r => r.RoleId == roleId)
            .Select(r => r.PanelUserId)
            .Distinct()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<int>> GetUserIdsByPermissionAsync(int permissionId, CancellationToken cancellationToken)
    {
        var viaRoles = context.Set<PanelUserRoleEntity>()
            .Where(ur => ur.Role.RolePermissions.Any(rp => rp.PermissionId == permissionId))
            .Select(ur => ur.PanelUserId);

        var viaOverrides = context.Set<PanelUserPermissionEntity>()
            .Where(p => p.PermissionId == permissionId)
            .Select(p => p.PanelUserId);

        return await viaRoles.Union(viaOverrides).ToListAsync(cancellationToken);
    }

    public async Task<int> BumpPermissionVersionAsync(IReadOnlyCollection<int> panelUserIds, DateTime now,
        CancellationToken cancellationToken)
    {
        if (panelUserIds.Count == 0)
            return 0;

        var ids = panelUserIds.Distinct().ToList();

        // ExecuteUpdateAsync (EF Core 7+) مستقیم روی دیتابیس می‌نویسد و ChangeTracker را به‌روز نمی‌کند؛
        // اگر یکی از این کاربران الان Tracked است، InvalidateSessions روی Entity خودش را صدا بزن.
        return await Users
            .Where(u => ids.Contains(u.Id))
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.PermissionVersion, u => u.PermissionVersion + 1)
                .SetProperty(u => u.LastPermissionChangeAt, now),
                cancellationToken);
    }

    public Task<int> CountActiveGlobalHoldersAsync(string permissionKey, int? excludeUserId, CancellationToken cancellationToken)
    {
        var key = permissionKey.Trim().ToLowerInvariant();

        return Users.AsNoTracking()
            .Where(u => u.IsActive && (excludeUserId == null || u.Id != excludeUserId))
            .Where(u => u.PanelUserRoles.Any(ur =>
                ur.ScopeType == AccessScopeType.Global &&
                ur.Role.IsActive &&
                ur.Role.RolePermissions.Any(rp => rp.Permission.Key == key && rp.Permission.IsActive)))
            .Where(u => !u.PanelUserPermissions.Any(p =>
                p.Effect == PermissionEffect.Deny &&
                p.ScopeType == AccessScopeType.Global &&
                p.Permission.Key == key))
            .CountAsync(cancellationToken);
    }

    // ── نوشتن ────────────────────────────────────────────────────────────

    public async Task AddAsync(PanelUserEntity user, CancellationToken cancellationToken) =>
        await Users.AddAsync(user, cancellationToken);

    public Task TouchLastLoginAsync(int panelUserId, DateTime now, CancellationToken cancellationToken) =>
        Users.Where(u => u.Id == panelUserId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.LastLoginAt, now), cancellationToken);

    // ── کمکی ─────────────────────────────────────────────────────────────

    private static IQueryable<PanelUserEntity> WithPermissions(IQueryable<PanelUserEntity> query) =>
        query
            .AsSplitQuery()
            .Include(u => u.PanelUserRoles)
                .ThenInclude(r => r.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .Include(u => u.PanelUserPermissions)
                .ThenInclude(p => p.Permission);

    /// <summary>همان قاعدهٔ PanelUserEntity.Create. ⚠ اگر کاربرهای فعلی با حروف بزرگ ثبت شده‌اند، یکی‌سازی کن.</summary>
    private static string NormalizeUserName(string userName) => userName.Trim().ToLowerInvariant();
}
