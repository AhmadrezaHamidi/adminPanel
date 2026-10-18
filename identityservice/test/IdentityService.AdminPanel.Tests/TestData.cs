namespace IdentityService.AdminPanel.Tests;

/// <summary>ساخت کاربر، نقش و ردیف‌های PanelMenu در حافظه (بدون دیتابیس).</summary>
internal static class TestData
{
    public static readonly DateTime Now = new(2026, 10, 17, 8, 0, 0, DateTimeKind.Utc);
    public const int Actor = 1;

    private static int _ids = 100;

    /// <summary>ردیف کاتالوگ مجوز: PanelMenu با PermissionKey (پیش‌فرض: سرویس زیر یک تب).</summary>
    public static PanelMenuEntity Menu(string key, bool active = true, bool isInternal = true) => new()
    {
        Id = ++_ids,
        Title = key,
        PermissionKey = key,
        IsInternalMenu = isInternal,
        IsActive = active,
        CreationTime = Now,
    };

    /// <summary>منوی فعلی پروژه بدون کلید (جزو کاتالوگ مجوز پنل نیست).</summary>
    public static PanelMenuEntity LegacyMenu(string title, string url) => new()
    {
        Id = ++_ids,
        Title = title,
        Url = url,
        IsRootMenu = true,
        IsActive = true,
        CreationTime = Now,
    };

    public static RoleEntity Role(string title, AccessScopeType scope, params PanelMenuEntity[] menus)
    {
        var role = RoleEntity.Create(0, title, title, null, scope, Actor, Now);
        role.Id = ++_ids;
        foreach (var m in menus)
            role.RolePanelMenus.Add(new RolePanelMenuEntity { Id = ++_ids, RoleId = role.Id, Role = role, PanelMenuId = m.Id, PanelMenu = m });
        return role;
    }

    public static RoleEntity SystemRole(string title, AccessScopeType scope, params PanelMenuEntity[] menus)
    {
        var role = Role(title, scope, menus);
        role.IsSystem = true;
        return role;
    }

    public static PanelUserEntity User(string userName = "user", string? branchCode = "150002")
    {
        var user = PanelUserEntity.Create(++_ids, userName, "hash", "کاربر تست", null, null, Now);
        user.Id = ++_ids;
        user.SetBranch(branchCode, branchCode is null ? null : "شعبه " + branchCode);
        return user;
    }

    public static PanelUserEntity UserWith(RoleEntity role, string? branchCode = "150002", string? companyId = null)
    {
        var user = User(branchCode: branchCode);
        user.ReplaceRoles([role], companyId);
        foreach (var assignment in user.PanelUserRoles)
            assignment.PanelUser = user;
        return user;
    }

    public static ResourceScope Branch(string code) => new(code, null);
    public static ResourceScope Company(string id, string? branch = null) => new(branch, id);

    public static IdentityDomainException Throws(Action action, string code)
    {
        var ex = Assert.Throws<IdentityDomainException>(action);
        Assert.Equal(code, ex.Code);
        return ex;
    }
}
