using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Infrastructure.DBContext;   // ⚠ namespace واقعی ApplicationDBContext
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories;

/// <summary>
/// طرف خواندن مدیریت کاربران: Projection مستقیم به DTO، بدون Tracking.
/// فیلتر و Count همیشه قبل از Skip/Take.
/// </summary>
public sealed class UserManagementReadRepository(ApplicationDBContext context) : IUserManagementReadRepository
{
    private IQueryable<PermissionEntity> Permissions => context.Set<PermissionEntity>().AsNoTracking();
    private IQueryable<RoleEntity> Roles => context.Set<RoleEntity>().AsNoTracking();
    private IQueryable<PanelUserEntity> Users => context.Set<PanelUserEntity>().AsNoTracking();

    // ── مجوزها ──────────────────────────────────────────────────────────

    public async Task<PagedResponse<PermissionListItemDto>> SearchPermissionsAsync(SearchPermissionsQuery query, CancellationToken ct)
    {
        var q = Permissions;
        if (!string.IsNullOrWhiteSpace(query.Term))
        {
            var term = query.Term.Trim();
            q = q.Where(p => p.Key.Contains(term) || p.Title.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(query.ServiceName)) q = q.Where(p => p.ServiceName == query.ServiceName);
        if (query.IsActive is not null) q = q.Where(p => p.IsActive == query.IsActive);

        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(p => p.ServiceName).ThenBy(p => p.SortOrder).ThenBy(p => p.Id)
            .Skip(Skip(query.Page, query.PageSize)).Take(Take(query.PageSize))
            .Select(p => new PermissionListItemDto(p.Id, p.Key, p.ServiceName, p.Kind, p.Title, p.ParentId, p.IsActive))
            .ToListAsync(ct);

        return new PagedResponse<PermissionListItemDto>(items, total, Page(query.Page), Take(query.PageSize));
    }

    public async Task<IReadOnlyList<PermissionTreeNodeDto>> GetPermissionTreeAsync(string? serviceName, CancellationToken ct)
    {
        var q = Permissions;
        if (!string.IsNullOrWhiteSpace(serviceName)) q = q.Where(p => p.ServiceName == serviceName);

        var all = await q.Select(p => new { p.Id, p.ParentId, p.Key, p.Kind, p.Title, p.Description, p.IsActive, p.SortOrder })
            .ToListAsync(ct);

        var byParent = all.ToLookup(p => p.ParentId);
        var ids = all.Select(p => p.Id).ToHashSet();

        IReadOnlyList<PermissionTreeNodeDto> Build(int? parentId) =>
            byParent[parentId].OrderBy(p => p.SortOrder).ThenBy(p => p.Id)
                .Select(p => new PermissionTreeNodeDto(p.Id, p.Key, p.Kind, p.Title, p.Description, p.IsActive, Build(p.Id)))
                .ToList();

        // ریشه‌ها: بدون والد، یا والدی که در فیلتر سرویس نیامده
        return all.Where(p => p.ParentId is null || !ids.Contains(p.ParentId.Value))
            .OrderBy(p => p.SortOrder).ThenBy(p => p.Id)
            .Select(p => new PermissionTreeNodeDto(p.Id, p.Key, p.Kind, p.Title, p.Description, p.IsActive, Build(p.Id)))
            .ToList();
    }

    public Task<PermissionDetailsDto?> GetPermissionAsync(int id, CancellationToken ct) =>
        Permissions.Where(p => p.Id == id)
            .Select(p => new PermissionDetailsDto(p.Id, p.Key, p.ServiceName, p.Kind, p.Title, p.Description,
                p.ParentId, p.SortOrder, p.IsActive, p.CreatedAt))
            .FirstOrDefaultAsync(ct);

    // ── نقش‌ها ──────────────────────────────────────────────────────────

    public async Task<PagedResponse<RoleListItemDto>> SearchRolesAsync(SearchRolesQuery query, CancellationToken ct)
    {
        var kind = (int)query.Kind;
        var q = Roles.Where(r => r.Kind == kind);
        if (!string.IsNullOrWhiteSpace(query.Term))
        {
            var term = query.Term.Trim();
            q = q.Where(r => r.Title.Contains(term) || r.PersianTitle.Contains(term));
        }
        if (query.IsActive is not null) q = q.Where(r => r.IsActive == query.IsActive);

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(r => r.IsSystem).ThenBy(r => r.PersianTitle)
            .Skip(Skip(query.Page, query.PageSize)).Take(Take(query.PageSize))
            .Select(r => new RoleListItemDto(r.Id, r.Title, r.PersianTitle, (PanelRoleKind)r.Kind, r.AllowedScopeType,
                r.IsSystem, r.IsActive, r.PanelUserRoles.Select(u => u.PanelUserId).Distinct().Count(), r.CreatedAt))
            .ToListAsync(ct);

        return new PagedResponse<RoleListItemDto>(items, total, Page(query.Page), Take(query.PageSize));
    }

    public async Task<RoleDetailsDto?> GetRoleAsync(int id, PanelRoleKind kind, CancellationToken ct)
    {
        var k = (int)kind;
        var row = await Roles.Where(r => r.Id == id && r.Kind == k)
            .Select(r => new
            {
                r.Id, r.Title, r.PersianTitle, r.Description, r.Kind, r.AllowedScopeType, r.IsSystem, r.IsActive,
                PermissionIds = r.RolePermissions.Select(rp => rp.PermissionId).ToList(),
                UserCount = r.PanelUserRoles.Select(u => u.PanelUserId).Distinct().Count(),
                r.CreatedAt, r.CreatedByPanelUserId, r.UpdatedAt, r.UpdatedByPanelUserId, r.RowVersion,
            })
            .FirstOrDefaultAsync(ct);
        if (row is null) return null;

        var names = await UserNamesAsync([row.CreatedByPanelUserId, row.UpdatedByPanelUserId], ct);

        return new RoleDetailsDto(row.Id, row.Title, row.PersianTitle, row.Description, (PanelRoleKind)row.Kind,
            row.AllowedScopeType, row.IsSystem, row.IsActive, row.PermissionIds.OrderBy(x => x).ToList(), row.UserCount,
            row.CreatedAt, Name(names, row.CreatedByPanelUserId), row.UpdatedAt, Name(names, row.UpdatedByPanelUserId),
            RowVersionConverter.ToToken(row.RowVersion) ?? string.Empty);
    }

    public async Task<AccessMatrixDto> GetAccessMatrixAsync(GetAccessMatrixQuery query, CancellationToken ct)
    {
        var roles = Roles;
        if (query.Kind is not null) { var k = (int)query.Kind; roles = roles.Where(r => r.Kind == k); }

        var permissions = Permissions;
        if (!string.IsNullOrWhiteSpace(query.ServiceName)) permissions = permissions.Where(p => p.ServiceName == query.ServiceName);

        var roleRows = (await roles.OrderBy(r => r.Kind).ThenBy(r => r.PersianTitle)
                .Select(r => new { r.Id, r.PersianTitle, r.Kind, r.IsSystem, r.RowVersion,
                    PermissionIds = r.RolePermissions.Select(rp => rp.PermissionId).ToList() })
                .ToListAsync(ct))
            .Select(r => new AccessMatrixRoleDto(r.Id, r.PersianTitle, (PanelRoleKind)r.Kind, r.IsSystem, r.PermissionIds,
                RowVersionConverter.ToToken(r.RowVersion) ?? string.Empty))
            .ToList();

        var permissionRows = await permissions.OrderBy(p => p.ServiceName).ThenBy(p => p.SortOrder).ThenBy(p => p.Id)
            .Select(p => new PermissionListItemDto(p.Id, p.Key, p.ServiceName, p.Kind, p.Title, p.ParentId, p.IsActive))
            .ToListAsync(ct);

        return new AccessMatrixDto(roleRows, permissionRows);
    }

    public async Task<IReadOnlyList<RoleLookupDto>> GetRoleLookupAsync(PanelRoleKind? kind, CancellationToken ct)
    {
        var q = Roles.Where(r => r.IsActive);
        if (kind is not null) { var k = (int)kind; q = q.Where(r => r.Kind == k); }

        return await q.OrderBy(r => r.Kind).ThenBy(r => r.PersianTitle)
            .Select(r => new RoleLookupDto(r.Id, r.PersianTitle, (PanelRoleKind)r.Kind, r.AllowedScopeType))
            .ToListAsync(ct);
    }

    // ── کاربران ─────────────────────────────────────────────────────────

    public async Task<PagedResponse<PanelUserListItemDto>> SearchPanelUsersAsync(SearchPanelUsersQuery query, CancellationToken ct)
    {
        var q = Users;
        if (!string.IsNullOrWhiteSpace(query.Term))
        {
            var term = query.Term.Trim();
            q = q.Where(u => u.UserName.Contains(term) ||
                             (u.FullName != null && u.FullName.Contains(term)) ||
                             (u.UserCode != null && u.UserCode.Contains(term)) ||
                             (u.BranchCode != null && u.BranchCode.Contains(term)) ||
                             (u.BranchName != null && u.BranchName.Contains(term)));
        }
        if (query.IsActive is not null) q = q.Where(u => u.IsActive == query.IsActive);
        if (query.RoleId is not null) q = q.Where(u => u.PanelUserRoles.Any(r => r.RoleId == query.RoleId));
        if (query.ScopeType is not null)
            q = q.Where(u => u.PanelUserRoles.Any(r =>
                r.ScopeType == query.ScopeType && (query.ScopeId == null || r.ScopeId == query.ScopeId)));

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(u => u.CreationTime).ThenByDescending(u => u.Id)
            .Skip(Skip(query.Page, query.PageSize)).Take(Take(query.PageSize))
            .Select(u => new PanelUserListItemDto(u.Id, u.UserName, u.FullName, u.UserCode, u.BranchCode, u.BranchName, u.IsActive,
                u.CreationTime, u.LastLoginAt,
                u.PanelUserRoles.Select(r => new RoleAssignmentDto(r.RoleId, r.Role.PersianTitle, r.ScopeType, r.ScopeId, null)).ToList()))
            .ToListAsync(ct);

        return new PagedResponse<PanelUserListItemDto>(items, total, Page(query.Page), Take(query.PageSize));
    }

    public async Task<PanelUserDetailsDto?> GetPanelUserAsync(int id, CancellationToken ct)
    {
        var row = await Users.Where(u => u.Id == id)
            .Select(u => new
            {
                u.Id, u.UserName, u.FullName, u.UserCode, u.BranchCode, u.BranchName, u.Email, u.IsActive,
                u.CreationTime, u.LastLoginAt, u.LastPermissionChangeAt, u.RowVersion,
                Roles = u.PanelUserRoles
                    .Select(r => new RoleAssignmentDto(r.RoleId, r.Role.PersianTitle, r.ScopeType, r.ScopeId, null)).ToList(),
                Overrides = u.PanelUserPermissions
                    .Select(o => new PermissionOverrideDto(o.PermissionId, o.Permission.Key, o.Permission.Title, o.Effect, o.ScopeType, o.ScopeId)).ToList(),
            })
            .AsSplitQuery()
            .FirstOrDefaultAsync(ct);
        if (row is null) return null;

        return new PanelUserDetailsDto(row.Id, row.UserName, row.FullName, row.UserCode, row.BranchCode, row.BranchName,
            row.Email, row.IsActive,
            row.CreationTime, row.LastLoginAt, row.LastPermissionChangeAt, row.Roles, row.Overrides,
            RowVersionConverter.ToToken(row.RowVersion) ?? string.Empty);
    }

    // ── لاگ امنیتی ──────────────────────────────────────────────────────

    public async Task<PagedResponse<SecurityAuditItemDto>> SearchSecurityAuditAsync(SearchSecurityAuditQuery query, CancellationToken ct)
    {
        var q = context.Set<PanelSecurityAuditLogEntity>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Action)) q = q.Where(a => a.Action == query.Action);
        if (!string.IsNullOrWhiteSpace(query.TargetType)) q = q.Where(a => a.TargetType == query.TargetType);
        if (!string.IsNullOrWhiteSpace(query.TargetId)) q = q.Where(a => a.TargetId == query.TargetId);
        if (query.ActorPanelUserId is not null) q = q.Where(a => a.ActorPanelUserId == query.ActorPanelUserId);
        if (query.From is not null) q = q.Where(a => a.CreatedAt >= query.From);
        if (query.To is not null) q = q.Where(a => a.CreatedAt <= query.To);
        if (!string.IsNullOrWhiteSpace(query.Term))
        {
            var term = query.Term.Trim();
            q = q.Where(a => a.Action.Contains(term) || (a.TargetId != null && a.TargetId.Contains(term)));
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Skip(Skip(query.Page, query.PageSize)).Take(Take(query.PageSize))
            .Select(a => new SecurityAuditItemDto(a.Id, a.Action, a.ActorPanelUserId,
                context.Set<PanelUserEntity>().Where(u => u.Id == a.ActorPanelUserId)
                    .Select(u => u.FullName ?? u.UserName).FirstOrDefault(),
                a.TargetType, a.TargetId, a.BeforeJson, a.AfterJson, a.Ip, a.CreatedAt))
            .ToListAsync(ct);

        return new PagedResponse<SecurityAuditItemDto>(items, total, Page(query.Page), Take(query.PageSize));
    }

    // ── کمکی ────────────────────────────────────────────────────────────

    private const int MaxPageSize = 100;
    private static int Page(int page) => Math.Max(1, page);
    private static int Take(int pageSize) => Math.Clamp(pageSize, 1, MaxPageSize);
    private static int Skip(int page, int pageSize) => (Page(page) - 1) * Take(pageSize);

    private async Task<Dictionary<int, string>> UserNamesAsync(IEnumerable<int?> ids, CancellationToken ct)
    {
        var list = ids.Where(i => i is not null).Select(i => i!.Value).Distinct().ToList();
        if (list.Count == 0) return [];
        return await Users.Where(u => list.Contains(u.Id))
            .Select(u => new { u.Id, Name = u.FullName ?? u.UserName })
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);
    }

    private static string? Name(Dictionary<int, string> names, int? id) =>
        id is not null && names.TryGetValue(id.Value, out var n) ? n : null;

    public async Task<IReadOnlyList<Application.Contracts.Authentication.PanelMenuRow>> GetActiveMenuRowsAsync(CancellationToken cancellationToken) =>
        await context.Set<PanelMenuEntity>().AsNoTracking()
            .Where(m => m.IsActive)
            .Select(m => new Application.Contracts.Authentication.PanelMenuRow(
                m.Id, m.ParentId, m.Title, m.EnTitle, m.Url, m.IconName, m.SortOrder,
                m.RequiredPermission != null ? m.RequiredPermission.Key : null,
                m.RequiredPermission != null && m.RequiredPermission.IsActive))
            .ToListAsync(cancellationToken);
}
