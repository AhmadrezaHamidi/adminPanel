using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;

namespace IdentityService.Domain.Tests;

/// <summary>ساخت داده‌های تست بدون دیتابیس.</summary>
internal static class TestData
{
    public static readonly DateTime Now = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);
    private static int _nextId = 1000;

    public static PermissionEntity Permission(string key, bool active = true)
    {
        var p = PermissionEntity.Create(key, "Admin", PermissionKind.Action, key, null, Now);
        p.Id = Interlocked.Increment(ref _nextId);
        if (!active) p.Deactivate();
        return p;
    }

    public static RoleEntity Role(AccessScopeType scopeType, params PermissionEntity[] permissions)
    {
        var role = RoleEntity.Create(0, "role", "نقش", null, scopeType, 1, Now);
        role.Id = Interlocked.Increment(ref _nextId);
        foreach (var p in permissions)
            role.RolePermissions.Add(new RolePermissionEntity { RoleId = role.Id, Role = role, PermissionId = p.Id, Permission = p });
        return role;
    }

    public static PanelUserEntity User(int id = 10)
    {
        var user = PanelUserEntity.Create(1, "User.One", "hash", "کاربر تست", "U100", null, 1, Now);
        user.Id = id;
        return user;
    }
}
