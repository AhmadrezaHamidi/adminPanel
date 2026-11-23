using IdentityService.Domain.Entity;
using IdentityService.Domain.Services.UserManagementPanel;
using IdentityService.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure.Repositories.UserManagementPanel;

public sealed class PanelAccessControlRepository : IPanelAccessControlRepository
{
    private readonly ApplicationDBContext _db;

    public PanelAccessControlRepository(ApplicationDBContext db)
    {
        _db = db;
    }

    private static int NormalizePage(int page) => page <= 0 ? 1 : page;
    private static int NormalizePageSize(int pageSize) => pageSize is <= 0 or > 200 ? 20 : pageSize;

    // ── تب ۱: مدیریت دسترسی‌ها ────────────────────────────────────────────────
    public async Task<(List<PanelMenuEntity> Items, int Total)> SearchAccessesAsync(
        string? term, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _db.PanelMenu.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(term))
            query = query.Where(m => m.Title.Contains(term));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(m => m.Id)
            .Skip((NormalizePage(page) - 1) * NormalizePageSize(pageSize))
            .Take(NormalizePageSize(pageSize))
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<PanelMenuEntity?> GetAccessAsync(int id, CancellationToken cancellationToken)
        => _db.PanelMenu.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<bool> AccessTitleExistsAsync(string title, int? exceptId, CancellationToken cancellationToken)
        => _db.PanelMenu.AnyAsync(m => m.Title == title && (exceptId == null || m.Id != exceptId), cancellationToken);

    public async Task<int> AddAccessAsync(PanelMenuEntity access, CancellationToken cancellationToken)
    {
        await _db.PanelMenu.AddAsync(access, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        return access.Id;
    }

    public async Task<bool> UpdateAccessAsync(PanelMenuEntity access, CancellationToken cancellationToken)
    {
        var current = await _db.PanelMenu.FirstOrDefaultAsync(m => m.Id == access.Id, cancellationToken);
        if (current is null) return false;

        current.Title = access.Title;
        current.EnTitle = access.EnTitle;
        current.Url = access.Url;
        current.IconName = access.IconName;
        current.ParentId = access.ParentId;
        current.Description = access.Description;
        current.IsActive = access.IsActive;

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ── تب ۲ و ۳: مجوزها (Kind=0) و گروه‌ها (Kind=1) ─────────────────────────
    public async Task<(List<RoleEntity> Items, int Total)> SearchRolesAsync(
        int kind, string? term, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _db.Role.AsNoTracking().Where(r => r.Kind == kind);

        if (!string.IsNullOrWhiteSpace(term))
            query = query.Where(r => r.PersianTitle.Contains(term) || r.Title.Contains(term));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(r => r.Id)
            .Skip((NormalizePage(page) - 1) * NormalizePageSize(pageSize))
            .Take(NormalizePageSize(pageSize))
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<RoleEntity?> GetRoleAsync(int id, int kind, CancellationToken cancellationToken)
        => _db.Role.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id && r.Kind == kind, cancellationToken);

    public Task<bool> RoleTitleExistsAsync(int kind, string title, int? exceptId, CancellationToken cancellationToken)
        => _db.Role.AnyAsync(
            r => r.Kind == kind && r.PersianTitle == title && (exceptId == null || r.Id != exceptId),
            cancellationToken);

    public async Task<int> AddRoleAsync(RoleEntity role, List<int> menuIds, List<int> panelUserIds, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        await _db.Role.AddAsync(role, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await ReplaceRoleLinksAsync(role.Id, menuIds, panelUserIds, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return role.Id;
    }

    public async Task<bool> UpdateRoleAsync(RoleEntity role, List<int> menuIds, List<int> panelUserIds, CancellationToken cancellationToken)
    {
        var current = await _db.Role.FirstOrDefaultAsync(r => r.Id == role.Id && r.Kind == role.Kind, cancellationToken);
        if (current is null) return false;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        current.PersianTitle = role.PersianTitle;
        current.Title = role.Title;
        current.Description = role.Description;
        current.IsActive = role.IsActive;
        await _db.SaveChangesAsync(cancellationToken);

        await ReplaceRoleLinksAsync(current.Id, menuIds, panelUserIds, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    /// <summary>
    /// جایگزینی کامل دسترسی‌ها و کاربرانِ یک نقش/گروه.
    /// فرم طرح، فهرست کامل را می‌فرستد نه تغییرات جزئی — پس حذف‌وثبت دوباره،
    /// هم ساده‌تر است هم با آنچه کاربر در صفحه می‌بیند یکی می‌ماند.
    /// </summary>
    private async Task ReplaceRoleLinksAsync(int roleId, List<int> menuIds, List<int> panelUserIds, CancellationToken cancellationToken)
    {
        var currentMenus = await _db.RolePanelMenu.Where(x => x.RoleId == roleId).ToListAsync(cancellationToken);
        _db.RolePanelMenu.RemoveRange(currentMenus);

        var currentUsers = await _db.PanelUserRole.Where(x => x.RoleId == roleId).ToListAsync(cancellationToken);
        _db.PanelUserRole.RemoveRange(currentUsers);

        await _db.SaveChangesAsync(cancellationToken);

        if (menuIds.Count > 0)
        {
            var validMenuIds = await _db.PanelMenu
                .Where(m => menuIds.Contains(m.Id))
                .Select(m => m.Id)
                .ToListAsync(cancellationToken);

            await _db.RolePanelMenu.AddRangeAsync(
                validMenuIds.Distinct().Select(id => new RolePanelMenuEntity { RoleId = roleId, PanelMenuId = id }),
                cancellationToken);
        }

        if (panelUserIds.Count > 0)
        {
            var validUserIds = await _db.PanelUser
                .Where(u => panelUserIds.Contains(u.Id))
                .Select(u => u.Id)
                .ToListAsync(cancellationToken);

            await _db.PanelUserRole.AddRangeAsync(
                validUserIds.Distinct().Select(id => new PanelUserRoleEntity { RoleId = roleId, PanelUserId = id }),
                cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<List<int>> GetRoleMenuIdsAsync(int roleId, CancellationToken cancellationToken)
        => _db.RolePanelMenu.AsNoTracking()
            .Where(x => x.RoleId == roleId)
            .Select(x => x.PanelMenuId)
            .ToListAsync(cancellationToken);

    public Task<List<PanelUserEntity>> GetRoleUsersAsync(int roleId, CancellationToken cancellationToken)
        => _db.PanelUserRole.AsNoTracking()
            .Where(x => x.RoleId == roleId)
            .Select(x => x.PanelUser)
            .ToListAsync(cancellationToken);

    public Task<List<PanelUserEntity>> GetPanelUsersByUserNamesAsync(List<string> userNames, CancellationToken cancellationToken)
        => _db.PanelUser.AsNoTracking()
            .Where(u => userNames.Contains(u.UserName))
            .ToListAsync(cancellationToken);

    // ── تب ۴: کاربران پنل ────────────────────────────────────────────────────
    public async Task<(List<PanelUserEntity> Items, int Total)> SearchPanelUsersAsync(
        string? term, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = _db.PanelUser.AsNoTracking()
            .Include(u => u.Person)
            .Include(u => u.PanelUserRoles).ThenInclude(r => r.Role)
            .AsQueryable();

        // جستجو: نام کاربری، ایمیل، نام، کد کاربر یا شعبه (placeholder «جستجوی کاربر» فرانت)
        if (!string.IsNullOrWhiteSpace(term))
            query = query.Where(u => u.UserName.Contains(term) || u.Email.Contains(term)
                || (u.UserCode != null && u.UserCode.Contains(term))
                || (u.BranchCode != null && u.BranchCode.Contains(term))
                || (u.BranchName != null && u.BranchName.Contains(term))
                || (u.Person.FirstName != null && u.Person.FirstName.Contains(term))
                || (u.Person.LastName != null && u.Person.LastName.Contains(term)));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(u => u.Id)
            .Skip((NormalizePage(page) - 1) * NormalizePageSize(pageSize))
            .Take(NormalizePageSize(pageSize))
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public Task<PanelUserEntity?> GetPanelUserAsync(int id, CancellationToken cancellationToken)
        => _db.PanelUser.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task<bool> SetPanelUserActiveAsync(int id, bool isActive, CancellationToken cancellationToken)
    {
        var user = await _db.PanelUser.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null) return false;

        user.IsActive = isActive;
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ── تب ۴: تعریف و ویرایش کاربر ───────────────────────────────────────────
    public Task<PanelUserEntity?> GetPanelUserWithRolesAsync(int id, CancellationToken cancellationToken)
        => _db.PanelUser.AsNoTracking()
            .Include(u => u.Person)
            .Include(u => u.PanelUserRoles).ThenInclude(r => r.Role)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<bool> PanelUserNameExistsAsync(string userName, CancellationToken cancellationToken)
        => _db.PanelUser.AnyAsync(u => u.UserName == userName, cancellationToken);

    public Task<bool> PanelUserCodeExistsAsync(string userCode, int? exceptId, CancellationToken cancellationToken)
        => _db.PanelUser.AnyAsync(u => u.UserCode == userCode && (exceptId == null || u.Id != exceptId), cancellationToken);

    public Task<bool> PanelUserEmailExistsAsync(string email, int? exceptId, CancellationToken cancellationToken)
        => _db.PanelUser.AnyAsync(u => u.IsActive && u.Email == email && (exceptId == null || u.Id != exceptId), cancellationToken);

    public Task<List<RoleEntity>> GetRolesByIdsAsync(List<int> roleIds, CancellationToken cancellationToken)
        => _db.Role.AsNoTracking().Where(r => roleIds.Contains(r.Id)).ToListAsync(cancellationToken);

    public Task<PersonEntity?> GetPersonByMobileAsync(string mobileNumber, CancellationToken cancellationToken)
        => _db.People.AsNoTracking().Include(p => p.PanelUser)
            .FirstOrDefaultAsync(p => p.MobileNumber == mobileNumber, cancellationToken);

    public Task<bool> MobileNumberExistsAsync(string mobileNumber, CancellationToken cancellationToken)
        => _db.People.AnyAsync(p => p.MobileNumber == mobileNumber, cancellationToken);

    public async Task<int> AddPanelUserAsync(PersonEntity? newPerson, int? existingPersonId, PanelUserEntity user, List<int> roleIds,
        CancellationToken cancellationToken, string? nationalCode = null)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        if (newPerson is not null)
        {
            await _db.People.AddAsync(newPerson, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            user.PersonId = newPerson.Id;
        }
        else
        {
            user.PersonId = existingPersonId ?? throw new ArgumentNullException(nameof(existingPersonId));
            // Person موجود بدون کد ملی ← کد ملیِ تأییدشده با شاهکار را ثبت کن
            if (nationalCode is not null)
            {
                var person = await _db.People.FirstAsync(p => p.Id == user.PersonId, cancellationToken);
                if (string.IsNullOrEmpty(person.NationalCode)) person.NationalCode = nationalCode;
            }
        }

        await _db.PanelUser.AddAsync(user, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await _db.PanelUserRole.AddRangeAsync(
            roleIds.Distinct().Select(roleId => new PanelUserRoleEntity { PanelUserId = user.Id, RoleId = roleId }),
            cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return user.Id;
    }

    public async Task<bool> UpdatePanelUserProfileAsync(int id, string? firstName, string? lastName, string? userCode, string? branchCode,
        string? branchName, string email, string? newUserName, CancellationToken cancellationToken,
        string? nationalCode = null, string? mobileNumber = null)
    {
        var user = await _db.PanelUser.Include(u => u.Person).FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null) return false;

        if (newUserName is not null) user.UserName = newUserName;
        user.UserCode = userCode;
        user.BranchCode = branchCode;
        user.BranchName = branchName;
        user.Email = email;
        if (user.Person is not null && (firstName is not null || lastName is not null))
        {
            user.Person.FirstName = firstName;
            user.Person.LastName = lastName;
        }
        if (user.Person is not null && nationalCode is not null) user.Person.NationalCode = nationalCode;
        if (user.Person is not null && mobileNumber is not null) user.Person.MobileNumber = mobileNumber;

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ReplacePanelUserRolesAsync(int id, List<int> roleIds, string? companyId, CancellationToken cancellationToken)
    {
        var user = await _db.PanelUser.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null) return false;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        user.CompanyId = companyId;
        var current = await _db.PanelUserRole.Where(x => x.PanelUserId == id).ToListAsync(cancellationToken);
        _db.PanelUserRole.RemoveRange(current);
        await _db.SaveChangesAsync(cancellationToken);

        await _db.PanelUserRole.AddRangeAsync(
            roleIds.Distinct().Select(roleId => new PanelUserRoleEntity { PanelUserId = id, RoleId = roleId }),
            cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SetPanelUserPasswordAsync(int id, string passwordHash, bool? mustChangePassword, CancellationToken cancellationToken)
    {
        var user = await _db.PanelUser.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
        if (user is null) return false;

        user.PasswordHash = passwordHash;
        if (mustChangePassword is not null) user.MustChangePassword = mustChangePassword.Value; // null = دست نخورد
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
