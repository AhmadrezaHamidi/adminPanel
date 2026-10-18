namespace IdentityService.AdminPanel.Tests;

/// <summary>ساخت کاربر، نقش و مجوز در حافظه (بدون دیتابیس).</summary>
internal static class TestData
{
    public static readonly DateTime Now = new(2026, 10, 17, 8, 0, 0, DateTimeKind.Utc);
    public const int Actor = 1;

    private static int _ids = 100;

    // Key has a private setter (it never changes after publishing), so go through the factory
    public static PermissionEntity Permission(string key, bool active = true)
    {
        var permission = PermissionEntity.Create(key, key.StartsWith("admin.") ? "Admin" : "Facility", PermissionKind.Action, key, null, Now);
        permission.Id = ++_ids;
        permission.IsActive = active;
        return permission;
    }

    public static RoleEntity Role(string title, AccessScopeType scope, params PermissionEntity[] permissions)
    {
        var role = RoleEntity.Create(0, title, title, null, scope, Actor, Now);
        role.Id = ++_ids;
        foreach (var p in permissions)
            role.RolePermissions.Add(new RolePermissionEntity { RoleId = role.Id, Role = role, PermissionId = p.Id, Permission = p, CreatedAt = Now });
        return role;
    }

    public static RoleEntity SystemRole(string title, AccessScopeType scope, params PermissionEntity[] permissions)
    {
        var role = Role(title, scope, permissions);
        role.IsSystem = true;
        return role;
    }

    public static PanelUserEntity User(string userName = "user")
    {
        var user = PanelUserEntity.Create(++_ids, userName, "hash", "کاربر تست", null, null, Actor, Now);
        user.Id = ++_ids;
        return user;
    }

    public static PanelUserEntity UserWith(RoleEntity role, AccessScope scope)
    {
        var user = User();
        user.AssignRole(role, scope, Actor, Now);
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
