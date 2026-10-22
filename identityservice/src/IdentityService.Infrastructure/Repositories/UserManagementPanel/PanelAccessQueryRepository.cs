using IdentityService.Domain.Entity;
using IdentityService.Domain.Services.UserManagementPanel;
using IdentityService.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories.UserManagementPanel;

/// <summary>ثبت با Scrutor (نیم‌اسپیس Repositories در IoC/DependencyContainer)؛ ثبت دستی لازم نیست.</summary>
public sealed class PanelAccessQueryRepository : IPanelAccessQueryRepository
{
    private readonly ApplicationDBContext _db;

    public PanelAccessQueryRepository(ApplicationDBContext db)
    {
        _db = db;
    }

    public Task<PanelUserEntity?> GetActivePanelUserAsync(int panelUserId, CancellationToken cancellationToken)
        => _db.PanelUser.AsNoTracking().Include(u => u.Person)
            .FirstOrDefaultAsync(u => u.Id == panelUserId && u.IsActive, cancellationToken);

    public async Task<List<(int RoleId, byte AllowedScopeType)>> GetActiveRoleScopesAsync(
        int panelUserId, CancellationToken cancellationToken)
    {
        var roles = await _db.PanelUserRole.AsNoTracking()
            .Where(ur => ur.PanelUserId == panelUserId && ur.Role.IsActive)
            .Select(ur => new { ur.RoleId, ur.Role.AllowedScopeType })
            .ToListAsync(cancellationToken);

        return roles.Select(r => (r.RoleId, r.AllowedScopeType)).ToList();
    }

    /// <summary>
    /// کلیدهای مجوز هر نقش: فقط ActionName با پیشوند facility. یا admin. و بدون تکرار، همان‌جا در SQL
    /// (منوهای قدیمی بی‌کلید به برنامه نمی‌آیند). از IX_RolePanelMenu_RoleId استفاده می‌کند.
    /// </summary>
    public async Task<List<(int RoleId, string Key)>> GetActiveRoleKeysAsync(List<int> roleIds, CancellationToken cancellationToken)
    {
        var rows = await _db.RolePanelMenu.AsNoTracking()
            .Where(rm => roleIds.Contains(rm.RoleId) && rm.PanelMenu.IsActive && rm.PanelMenu.ActionName != null
                         && (rm.PanelMenu.ActionName!.StartsWith("facility.") || rm.PanelMenu.ActionName!.StartsWith("admin.")))
            .Select(rm => new { rm.RoleId, Key = rm.PanelMenu.ActionName! })
            .Distinct()
            .ToListAsync(cancellationToken);

        return rows.Select(r => (r.RoleId, r.Key)).ToList();
    }

    public async Task<List<PanelTestUser>> GetPanelUsersForTestAsync(CancellationToken cancellationToken)
    {
        var users = await _db.PanelUser.AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new
            {
                u.Id, u.UserName, u.Person.FirstName, u.Person.LastName, u.IsActive,
                u.UserCode, u.BranchCode, u.BranchName, u.CompanyId,
                Roles = u.PanelUserRoles.Where(ur => ur.Role.IsActive).Select(ur => ur.Role.Title).ToList(),
            })
            .ToListAsync(cancellationToken);

        return users.Select(u => new PanelTestUser(
            u.Id, u.UserName, $"{u.FirstName} {u.LastName}".Trim(), u.IsActive,
            u.UserCode, u.BranchCode, u.BranchName, u.CompanyId, u.Roles)).ToList();
    }

    public Task<List<int>> GetPanelUserIdsByRoleAsync(int roleId, CancellationToken cancellationToken)
        => _db.PanelUserRole.AsNoTracking()
            .Where(ur => ur.RoleId == roleId)
            .Select(ur => ur.PanelUserId)
            .ToListAsync(cancellationToken);

    public Task<List<int>> GetPanelUserIdsByMenuAsync(int panelMenuId, CancellationToken cancellationToken)
        => _db.RolePanelMenu.AsNoTracking()
            .Where(rm => rm.PanelMenuId == panelMenuId)
            .SelectMany(rm => rm.Role.PanelUserRoles.Select(ur => ur.PanelUserId))
            .Distinct()
            .ToListAsync(cancellationToken);

    public async Task<List<string>> GetActiveTokensAsync(List<int> panelUserIds, CancellationToken cancellationToken)
    {
        var mobiles = await GetMobileNumbersAsync(panelUserIds, cancellationToken);
        if (mobiles.Count == 0)
            return [];

        return await _db.ActiveTokens.AsNoTracking()
            .Where(t => t.IsActive && mobiles.Contains(t.MobileNumber) && t.Token != null && t.Token != "")
            .Select(t => t.Token)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> DeactivateActiveTokensAsync(List<int> panelUserIds, CancellationToken cancellationToken)
    {
        var mobiles = await GetMobileNumbersAsync(panelUserIds, cancellationToken);
        if (mobiles.Count == 0)
            return 0;

        // IsActive در ActiveTokenEntity فقط private set دارد ← به‌روزرسانی مستقیم
        return await _db.ActiveTokens
            .Where(t => t.IsActive && mobiles.Contains(t.MobileNumber))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.IsActive, false), cancellationToken);
    }

    private Task<List<string>> GetMobileNumbersAsync(List<int> panelUserIds, CancellationToken cancellationToken)
        => _db.PanelUser.AsNoTracking()
            .Where(u => panelUserIds.Contains(u.Id))
            .Select(u => u.Person.MobileNumber)
            .Where(m => m != null)
            .ToListAsync(cancellationToken);
}
