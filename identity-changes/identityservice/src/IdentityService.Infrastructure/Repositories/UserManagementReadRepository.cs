using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Infrastructure.Contexts;   // ⚠ namespace واقعی ApplicationDBContext
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories;

/// <summary>
/// [AdminPanel] خواندن برای تب‌های مدیریت کاربران (طرف Query). همه AsNoTracking و با Projection.
/// کاتالوگ مجوز = ردیف‌های PanelMenu با PermissionKey؛ ماتریس نقش = RolePanelMenu همان ردیف‌ها.
/// دامنهٔ انتساب از نقش (AllowedScopeType) و شعبه/شرکت خود کاربر ساخته می‌شود.
/// آخرین ورود از لاگ امنیتی (Login.Succeeded) خوانده می‌شود؛ ستون جدا روی PanelUser لازم نیست.
/// </summary>
public sealed class UserManagementReadRepository(ApplicationDBContext context) : IUserManagementReadRepository
{
    private IQueryable<PanelMenuEntity> Catalog => context.Set<PanelMenuEntity>().AsNoTracking().Where(m => m.PermissionKey != null);
    private IQueryable<RoleEntity> Roles => context.Set<RoleEntity>().AsNoTracking();
    private IQueryable<PanelUserEntity> Users => context.Set<PanelUserEntity>().AsNoTracking();
    private IQueryable<PanelSecurityAuditLogEntity> Audit => context.Set<PanelSecurityAuditLogEntity>().AsNoTracking();

    // ── تب ۱: دسترسی‌ها ──────────────────────────────────────────────────

    public async Task<PagedResponse<PermissionListItemDto>> SearchPermissionsAsync(SearchPermissionsQuery query, CancellationToken ct)
    {
        var q = ByService(Catalog, query.ServiceName);
        if (!string.IsNullOrWhiteSpace(query.Term))
        {
            var term = query.Term.Trim();
            q = q.Where(m => m.PermissionKey!.Contains(term) || m.Title.Contains(term));
        }
        if (query.IsActive is not null) q = q.Where(m => m.IsActive == query.IsActive);

        var total = await q.CountAsync(ct);
        var rows = await q.OrderBy(m => m.Id)
            .Skip(Skip(query.Page, query.PageSize)).Take(Take(query.PageSize))
            .ToListAsync(ct);
        return new PagedResponse<PermissionListItemDto>(rows.Select(ToListItem).ToList(), total, Page(query.Page), Take(query.PageSize));
    }

    public async Task<IReadOnlyList<PermissionTreeNodeDto>> GetPermissionTreeAsync(string? serviceName, CancellationToken ct)
    {
        var all = await ByService(Catalog, serviceName).ToListAsync(ct);
        var byParent = all.ToLookup(m => m.ParentId);
        var ids = all.Select(m => m.Id).ToHashSet();

        IReadOnlyList<PermissionTreeNodeDto> Build(int? parentId) =>
            byParent[parentId].OrderBy(m => m.Id).Select(ToNode).ToList();
        PermissionTreeNodeDto ToNode(PanelMenuEntity m) =>
            new(m.Id, m.PermissionKey!, m.Kind, m.Title, m.Description, m.IsActive, Build(m.Id));

        // ریشه: ردیفی که والد ندارد یا والدش جزو کاتالوگ نیست
        return all.Where(m => m.ParentId is null || !ids.Contains(m.ParentId.Value)).OrderBy(m => m.Id).Select(ToNode).ToList();
    }

    public async Task<PermissionDetailsDto?> GetPermissionAsync(int id, CancellationToken ct)
    {
        var m = await Catalog.FirstOrDefaultAsync(x => x.Id == id, ct);
        return m is null ? null : new PermissionDetailsDto(m.Id, m.PermissionKey!, m.ServiceName, m.Kind, m.Title, m.Description,
            m.ParentId, m.IsActive, m.CreationTime);
    }

    // ── تب ۲ و ۳: نقش‌ها و گروه‌ها ──────────────────────────────────────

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
                PermissionIds = r.RolePanelMenus.Where(rm => rm.PanelMenu.PermissionKey != null).Select(rm => rm.PanelMenuId).ToList(),
                UserCount = r.PanelUserRoles.Select(u => u.PanelUserId).Distinct().Count(),
                r.CreatedAt, r.CreatedByPanelUserId,
            })
            .FirstOrDefaultAsync(ct);
        if (row is null) return null;

        var names = await UserNamesAsync([row.CreatedByPanelUserId], ct);
        return new RoleDetailsDto(row.Id, row.Title, row.PersianTitle, row.Description, (PanelRoleKind)row.Kind,
            row.AllowedScopeType, row.IsSystem, row.IsActive, row.PermissionIds.Distinct().OrderBy(x => x).ToList(), row.UserCount,
            row.CreatedAt, Name(names, row.CreatedByPanelUserId));
    }

    public async Task<AccessMatrixDto> GetAccessMatrixAsync(GetAccessMatrixQuery query, CancellationToken ct)
    {
        var roles = Roles;
        if (query.Kind is not null) { var k = (int)query.Kind; roles = roles.Where(r => r.Kind == k); }

        var roleRows = await roles.OrderBy(r => r.Kind).ThenBy(r => r.PersianTitle)
            .Select(r => new AccessMatrixRoleDto(r.Id, r.PersianTitle, (PanelRoleKind)r.Kind, r.IsSystem,
                r.RolePanelMenus.Where(rm => rm.PanelMenu.PermissionKey != null).Select(rm => rm.PanelMenuId).Distinct().ToList()))
            .ToListAsync(ct);

        var permissions = await ByService(Catalog, query.ServiceName).OrderBy(m => m.Id).ToListAsync(ct);
        return new AccessMatrixDto(roleRows, permissions.Select(ToListItem).ToList());
    }

    public async Task<IReadOnlyList<RoleLookupDto>> GetRoleLookupAsync(PanelRoleKind? kind, CancellationToken ct)
    {
        var q = Roles.Where(r => r.IsActive);
        if (kind is not null) { var k = (int)kind; q = q.Where(r => r.Kind == k); }
        return await q.OrderBy(r => r.Kind).ThenBy(r => r.PersianTitle)
            .Select(r => new RoleLookupDto(r.Id, r.PersianTitle, (PanelRoleKind)r.Kind, r.AllowedScopeType))
            .ToListAsync(ct);
    }

    // ── تب ۴: کاربران ────────────────────────────────────────────────────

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
        {
            var type = query.ScopeType.Value;
            q = q.Where(u => u.PanelUserRoles.Any(r => r.Role.AllowedScopeType == type));
            if (query.ScopeId is not null)
                q = type == AccessScopeType.Branch ? q.Where(u => u.BranchCode == query.ScopeId)
                    : type == AccessScopeType.Company ? q.Where(u => u.CompanyId == query.ScopeId)
                    : q;
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(u => u.CreationTime).ThenByDescending(u => u.Id)
            .Skip(Skip(query.Page, query.PageSize)).Take(Take(query.PageSize))
            .Select(u => new PanelUserListItemDto(u.Id, u.UserName, u.FullName, u.UserCode, u.BranchCode, u.BranchName, u.IsActive,
                u.CreationTime,
                context.Set<PanelSecurityAuditLogEntity>().Where(a => a.ActorPanelUserId == u.Id && a.Action == SecurityAuditActions.LoginSucceeded).Max(a => (DateTime?)a.CreatedAt),
                u.PanelUserRoles.Select(r => new RoleAssignmentDto(r.RoleId, r.Role.PersianTitle, r.Role.AllowedScopeType,
                    r.Role.AllowedScopeType == AccessScopeType.Branch ? u.BranchCode
                        : r.Role.AllowedScopeType == AccessScopeType.Company ? u.CompanyId : null,
                    r.Role.AllowedScopeType == AccessScopeType.Branch ? u.BranchName : null)).ToList()))
            .ToListAsync(ct);
        return new PagedResponse<PanelUserListItemDto>(items, total, Page(query.Page), Take(query.PageSize));
    }

    public async Task<PanelUserDetailsDto?> GetPanelUserAsync(int id, CancellationToken ct)
    {
        var row = await Users.Where(u => u.Id == id)
            .Select(u => new
            {
                u.Id, u.UserName, u.FullName, u.UserCode, u.BranchCode, u.BranchName, u.Email, u.CompanyId, u.IsActive,
                u.CreationTime, LastLoginAt = context.Set<PanelSecurityAuditLogEntity>().Where(a => a.ActorPanelUserId == u.Id && a.Action == SecurityAuditActions.LoginSucceeded).Max(a => (DateTime?)a.CreatedAt),
                Roles = u.PanelUserRoles.Select(r => new { r.RoleId, r.Role.PersianTitle, r.Role.AllowedScopeType }).ToList(),
                Overrides = u.PanelUserMenus.Where(o => o.PanelMenu.PermissionKey != null)
                    .Select(o => new { o.PanelMenuId, o.PanelMenu.PermissionKey, o.PanelMenu.Title, o.Effect }).ToList(),
            })
            .AsSplitQuery()
            .FirstOrDefaultAsync(ct);
        if (row is null) return null;

        string? ScopeId(AccessScopeType type) => type switch
        {
            AccessScopeType.Branch => row.BranchCode,
            AccessScopeType.Company => row.CompanyId,
            _ => null,
        };

        var roles = row.Roles
            .Select(r => new RoleAssignmentDto(r.RoleId, r.PersianTitle, r.AllowedScopeType, ScopeId(r.AllowedScopeType),
                r.AllowedScopeType == AccessScopeType.Branch ? row.BranchName : null))
            .ToList();
        var userScope = row.Roles.Select(r => r.AllowedScopeType).DefaultIfEmpty(AccessScopeType.Global).First();
        var overrides = row.Overrides
            .OrderBy(o => o.PanelMenuId)
            .Select(o => new PermissionOverrideDto(o.PanelMenuId, o.PermissionKey!, o.Title, o.Effect, userScope, ScopeId(userScope)))
            .ToList();

        return new PanelUserDetailsDto(row.Id, row.UserName, row.FullName, row.UserCode, row.BranchCode, row.BranchName,
            row.Email, row.CompanyId, row.IsActive, row.CreationTime, row.LastLoginAt, roles, overrides);
    }

    // ── لاگ امنیتی ───────────────────────────────────────────────────────

    public async Task<PagedResponse<SecurityAuditItemDto>> SearchSecurityAuditAsync(SearchSecurityAuditQuery query, CancellationToken ct)
    {
        var q = Audit;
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

    // ── منو ──────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<Application.Contracts.Authentication.PanelMenuRow>> GetActiveMenuRowsAsync(CancellationToken cancellationToken) =>
        await context.Set<PanelMenuEntity>().AsNoTracking()
            .Where(m => m.IsActive)
            .Select(m => new Application.Contracts.Authentication.PanelMenuRow(
                m.Id, m.ParentId, m.Title, m.EnTitle, m.Url, m.IconName, m.IsInternalMenu, m.PermissionKey))
            .ToListAsync(cancellationToken);

    // ── کمک‌کارها ────────────────────────────────────────────────────────

    private static IQueryable<PanelMenuEntity> ByService(IQueryable<PanelMenuEntity> q, string? serviceName) =>
        string.IsNullOrWhiteSpace(serviceName) ? q
        : serviceName.Equals("Facility", StringComparison.OrdinalIgnoreCase) ? q.Where(m => m.PermissionKey!.StartsWith("facility."))
        : serviceName.Equals("Admin", StringComparison.OrdinalIgnoreCase) ? q.Where(m => m.PermissionKey!.StartsWith("admin."))
        : q.Where(m => !m.PermissionKey!.StartsWith("facility.") && !m.PermissionKey!.StartsWith("admin."));

    private static PermissionListItemDto ToListItem(PanelMenuEntity m) =>
        new(m.Id, m.PermissionKey!, m.ServiceName, m.Kind, m.Title, m.ParentId, m.IsActive);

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
}
