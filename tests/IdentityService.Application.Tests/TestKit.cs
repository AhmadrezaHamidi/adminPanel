using IdentityService.Application.Authorization;
using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Contracts.Transaction;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;

namespace IdentityService.Application.Tests;

/// <summary>زمان ثابت برای تست.</summary>
public sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public static readonly DateTimeOffset Default = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);
    public FixedClock() : this(Default) { }
    public override DateTimeOffset GetUtcNow() => now;
}

/// <summary>ساخت Entityها و کاربر جاری بدون دیتابیس.</summary>
public static class Build
{
    public static readonly DateTime Now = FixedClock.Default.UtcDateTime;
    private static int _id = 5000;
    private static readonly Dictionary<string, PermissionEntity> Catalog = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>هر کلید یک PermissionEntity ثابت دارد تا Id آن در همهٔ تست‌ها یکی باشد.</summary>
    public static PermissionEntity Permission(string key)
    {
        lock (Catalog)
        {
            if (!Catalog.TryGetValue(key, out var p))
            {
                p = PermissionEntity.Create(key, "Admin", PermissionKind.Action, key, null, Now);
                p.Id = Interlocked.Increment(ref _id);
                Catalog[key] = p;
            }
            return p;
        }
    }

    public static RoleEntity Role(AccessScopeType scopeType, params string[] keys)
    {
        var role = RoleEntity.Create(0, "r" + Interlocked.Increment(ref _id), "نقش", null, scopeType, 1, Now);
        role.Id = _id;
        role.RowVersion = [1, 2, 3, 4];
        foreach (var key in keys)
        {
            var p = Permission(key);
            role.RolePermissions.Add(new RolePermissionEntity { RoleId = role.Id, Role = role, PermissionId = p.Id, Permission = p });
        }
        return role;
    }

    public static PanelUserEntity User(int id, params (RoleEntity Role, AccessScope Scope)[] roles)
    {
        var user = PanelUserEntity.Create(1, "user" + id, "H:Old#Pass1", "کاربر " + id, "U" + id, null, 1, Now);
        user.Id = id;
        user.RowVersion = [9, 9, 9, 9];
        foreach (var (role, scope) in roles)
            user.AssignRole(role, scope, 1, Now);
        return user;
    }

    /// <summary>کاربر جاری با مجوزهای سراسری داده‌شده.</summary>
    public static CurrentPanelUser Actor(int id, params string[] globalKeys) =>
        ActorFrom(User(id, (Role(AccessScopeType.Global, globalKeys), AccessScope.Global)));

    public static CurrentPanelUser ActorFrom(PanelUserEntity user) =>
        new(user.Id, user.UserName, EffectivePermissions.Build(user));

    public static string Token(byte[] rowVersion) => RowVersionConverter.ToToken(rowVersion)!;

    public static ScopeInput Scope(AccessScope scope) => new() { ScopeType = scope.Type, ScopeId = scope.Id };
}

/// <summary>Mockهای مشترک Handlerها.</summary>
public sealed class Mocks
{
    public Mock<IPanelUserRepository> Users { get; } = new();
    public Mock<IPanelRoleRepository> Roles { get; } = new();
    public Mock<IPermissionRepository> Permissions { get; } = new();
    public Mock<IUserManagementReadRepository> Read { get; } = new();
    public Mock<ICurrentPanelUser> Current { get; } = new();
    public Mock<ISecurityAudit> Audit { get; } = new();
    public Mock<IUnitOfWork> UnitOfWork { get; } = new();
    public Mock<IPasswordHasher> Hasher { get; } = new();
    public FixedClock Clock { get; } = new();

    public Mocks()
    {
        Hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns<string>(p => "H:" + p);
        Hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns<string, string>((p, h) => h == "H:" + p);
        Read.Setup(r => r.GetPanelUserAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, CancellationToken _) => new PanelUserDetailsDto(id, "u", null, null, null, null, null, true, Build.Now,
                null, null, [], [], "AA=="));
        Read.Setup(r => r.GetRoleAsync(It.IsAny<int>(), It.IsAny<PanelRoleKind>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((int id, PanelRoleKind kind, CancellationToken _) => new RoleDetailsDto(id, "t", "ت", null, kind,
                AccessScopeType.Global, false, true, [], 0, null, null, null, null, "AA=="));
        Roles.Setup(r => r.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RoleEntity>());
    }

    public Mocks As(CurrentPanelUser actor)
    {
        Current.Setup(c => c.Value).Returns(actor);
        Current.Setup(c => c.ValueOrNull).Returns(actor);
        return this;
    }

    public Mocks WithUser(PanelUserEntity user)
    {
        Users.Setup(u => u.GetForUpdateAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        Users.Setup(u => u.GetWithPermissionsAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        return this;
    }

    public Mocks WithRoles(params RoleEntity[] roles)
    {
        Roles.Setup(r => r.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) => roles.Where(r => ids.Contains(r.Id)).ToList());
        return this;
    }

    public Mocks WithPermissions(params PermissionEntity[] permissions)
    {
        Permissions.Setup(r => r.GetByIdsAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) => permissions.Where(p => ids.Contains(p.Id)).ToList());
        return this;
    }

    /// <summary>تعداد ادمین‌های سراسری دیگر (برای حفاظت از آخرین ادمین).</summary>
    public Mocks OtherGlobalAdmins(int count)
    {
        Users.Setup(u => u.CountActiveGlobalHoldersAsync(AdminPermissionKeys.UsersAssign, It.IsAny<int?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(count);
        return this;
    }

    public AssignmentResolver Resolver => new(Roles.Object);
    public LastAdminGuard LastAdmin => new(Users.Object);
    public RolePermissionsUpdater RoleUpdater => new(Roles.Object, Permissions.Object, Users.Object, Audit.Object);

    public void VerifySaved() => UnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    public void VerifyNotSaved() => UnitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
}
