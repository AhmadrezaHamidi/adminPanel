using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.CreateRole;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.SetRoleActive;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdateAccessMatrix;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePermission;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdateRolePermissions;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using static IdentityService.Application.Tests.Build;
using Keys = IdentityService.Domain.Authorization.AdminPermissionKeys;

namespace IdentityService.Application.Tests.Commands;

public class CreateRoleTests
{
    private static CreateRoleCommandHandler Handler(Mocks m) =>
        new(m.Roles.Object, m.Permissions.Object, m.Read.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

    [Fact]
    public async Task Cannot_create_role_with_permission_actor_lacks()
    {
        var p = Permission("facility.loans.approve");
        var m = new Mocks().As(Actor(1, Keys.RolesWrite)).WithPermissions(p);

        var result = await Handler(m).Handle(new CreateRoleCommand
            { Title = "Approver", PersianTitle = "تأییدکننده", AllowedScopeType = AccessScopeType.Branch, PermissionIds = [p.Id] }, default);

        Assert.False(result.IsSuccess);
        m.Roles.Verify(r => r.AddAsync(It.IsAny<RoleEntity>(), default), Times.Never);
    }

    [Fact]
    public async Task Duplicate_title_and_unknown_permission_are_rejected()
    {
        var m = new Mocks().As(Actor(1, Keys.RolesWrite)).WithPermissions();
        m.Roles.Setup(r => r.TitleExistsAsync(0, "Dup", null, default)).ReturnsAsync(true);

        Assert.False((await Handler(m).Handle(new CreateRoleCommand { Title = "Dup", PersianTitle = "ت" }, default)).IsSuccess);
        Assert.False((await Handler(m).Handle(new CreateRoleCommand { Title = "New", PersianTitle = "ت", PermissionIds = [123456] }, default)).IsSuccess);
        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Creates_role_with_permissions()
    {
        var p = Permission(Keys.UsersRead);
        var m = new Mocks().As(Actor(1, Keys.RolesWrite, Keys.UsersRead)).WithPermissions(p);
        RoleEntity added = null;
        m.Roles.Setup(r => r.AddAsync(It.IsAny<RoleEntity>(), default)).Callback<RoleEntity, CancellationToken>((r, _) => added = r);

        var result = await Handler(m).Handle(new CreateRoleCommand
            { Kind = PanelRoleKind.Group, Title = "Viewers", PersianTitle = "بیننده", AllowedScopeType = AccessScopeType.Global, PermissionIds = [p.Id, p.Id] }, default);

        Assert.True(result.IsSuccess);
        Assert.Equal((int)PanelRoleKind.Group, added.Kind);
        Assert.Equal(p.Id, Assert.Single(added.RolePermissions).PermissionId);
        m.VerifySaved();
    }
}

public class UpdateRolePermissionsTests
{
    private static UpdateRolePermissionsCommandHandler Handler(Mocks m) =>
        new(m.RoleUpdater, m.Read.Object, m.Current.Object, m.UnitOfWork.Object, m.Clock);

    private static Mocks Setup(RoleEntity role, params string[] actorKeys)
    {
        var m = new Mocks().As(Actor(1, actorKeys));
        m.Roles.Setup(r => r.GetForUpdateAsync(role.Id, 0, default)).ReturnsAsync(role);
        return m;
    }

    [Fact]
    public async Task Change_bumps_version_of_every_user_with_role()
    {
        var role = Role(AccessScopeType.Branch, "facility.requests.read");
        var added = Permission("facility.requests.write");
        var m = Setup(role, Keys.RolesWrite, added.Key).WithPermissions(Permission("facility.requests.read"), added);
        m.Users.Setup(u => u.GetUserIdsByRoleAsync(role.Id, default)).ReturnsAsync([7, 8]);

        var result = await Handler(m).Handle(new UpdateRolePermissionsCommand
        {
            Id = role.Id, RowVersion = Token(role.RowVersion),
            PermissionIds = [Permission("facility.requests.read").Id, added.Id],
        }, default);

        Assert.True(result.IsSuccess);
        m.Users.Verify(u => u.BumpPermissionVersionAsync(It.Is<IReadOnlyCollection<int>>(ids => ids.SequenceEqual(new[] { 7, 8 })),
            It.IsAny<DateTime>(), default), Times.Once);
        m.VerifySaved();
    }

    [Fact]
    public async Task Version_is_bumped_only_after_save_committed()
    {
        var role = Role(AccessScopeType.Branch, "facility.requests.read");
        var added = Permission("facility.requests.write");
        var m = Setup(role, Keys.RolesWrite, added.Key).WithPermissions(Permission("facility.requests.read"), added);
        m.Users.Setup(u => u.GetUserIdsByRoleAsync(role.Id, default)).ReturnsAsync([7]);
        var order = new List<string>();
        m.UnitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("save")).ReturnsAsync(1);
        m.Users.Setup(u => u.BumpPermissionVersionAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("bump")).ReturnsAsync(1);

        await Handler(m).Handle(new UpdateRolePermissionsCommand
        {
            Id = role.Id, RowVersion = Token(role.RowVersion),
            PermissionIds = [Permission("facility.requests.read").Id, added.Id],
        }, default);

        // اگر bump قبل از commit برود، درخواست هم‌زمان مجوز قدیمی را زیر نسخهٔ جدید کش می‌کند
        Assert.Equal(["save", "bump"], order);
    }

    [Fact]
    public async Task Failed_save_does_not_bump_versions()
    {
        var role = Role(AccessScopeType.Branch, "facility.requests.read");
        var added = Permission("facility.requests.write");
        var m = Setup(role, Keys.RolesWrite, added.Key).WithPermissions(Permission("facility.requests.read"), added);
        m.Users.Setup(u => u.GetUserIdsByRoleAsync(role.Id, default)).ReturnsAsync([7]);
        m.UnitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("conflict"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => Handler(m).Handle(new UpdateRolePermissionsCommand
        {
            Id = role.Id, RowVersion = Token(role.RowVersion),
            PermissionIds = [Permission("facility.requests.read").Id, added.Id],
        }, default));

        m.Users.Verify(u => u.BumpPermissionVersionAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task No_change_means_no_bump_and_no_save()
    {
        var role = Role(AccessScopeType.Branch, "facility.requests.read");
        var m = Setup(role, Keys.RolesWrite).WithPermissions(Permission("facility.requests.read"));

        var result = await Handler(m).Handle(new UpdateRolePermissionsCommand
            { Id = role.Id, RowVersion = Token(role.RowVersion), PermissionIds = [Permission("facility.requests.read").Id] }, default);

        Assert.True(result.IsSuccess);
        m.Users.Verify(u => u.BumpPermissionVersionAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), default), Times.Never);
        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Adding_permission_actor_lacks_is_rejected_but_removing_is_allowed()
    {
        var role = Role(AccessScopeType.Global, "secret.key");
        var other = Permission("other.key");
        var m = Setup(role, Keys.RolesWrite).WithPermissions(other, Permission("secret.key"));

        Assert.False((await Handler(m).Handle(new UpdateRolePermissionsCommand
            { Id = role.Id, RowVersion = Token(role.RowVersion), PermissionIds = [other.Id] }, default)).IsSuccess);

        // حذف مجوزی که خودش ندارد مجاز است (کم کردن دسترسی ارتقا نیست)
        Assert.True((await Handler(m).Handle(new UpdateRolePermissionsCommand
            { Id = role.Id, RowVersion = Token(role.RowVersion), PermissionIds = [] }, default)).IsSuccess);
    }

    [Fact]
    public async Task System_role_keeps_assign_permission()
    {
        var role = Role(AccessScopeType.Global, Keys.UsersAssign);
        role.IsSystem = true;
        var m = Setup(role, Keys.RolesWrite).WithPermissions();

        var result = await Handler(m).Handle(new UpdateRolePermissionsCommand
            { Id = role.Id, RowVersion = Token(role.RowVersion), PermissionIds = [] }, default);

        Assert.Contains(LastAdminGuard.Message, result.Message);
        Assert.Single(role.RolePermissions);
    }

    [Fact]
    public async Task Stale_rowversion_is_conflict()
    {
        var role = Role(AccessScopeType.Global);
        var m = Setup(role, Keys.RolesWrite);

        var result = await Handler(m).Handle(new UpdateRolePermissionsCommand { Id = role.Id, RowVersion = "AAAA", PermissionIds = [] }, default);

        Assert.Contains(UserManagementResult.ConcurrencyMessage, result.Message);
    }
}

public class SetRoleActiveTests
{
    [Fact]
    public async Task System_role_cannot_be_deactivated_and_normal_role_bumps_users()
    {
        var system = Role(AccessScopeType.Global);
        system.IsSystem = true;
        var normal = Role(AccessScopeType.Global);
        var m = new Mocks().As(Actor(1, Keys.RolesWrite));
        m.Roles.Setup(r => r.GetForUpdateAsync(system.Id, 0, default)).ReturnsAsync(system);
        m.Roles.Setup(r => r.GetForUpdateAsync(normal.Id, 0, default)).ReturnsAsync(normal);
        m.Users.Setup(u => u.GetUserIdsByRoleAsync(normal.Id, default)).ReturnsAsync([3]);
        var handler = new SetRoleActiveCommandHandler(m.Roles.Object, m.Users.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

        Assert.False((await handler.Handle(new SetRoleActiveCommand { Id = system.Id, IsActive = false }, default)).IsSuccess);
        Assert.True(system.IsActive);

        Assert.True((await handler.Handle(new SetRoleActiveCommand { Id = normal.Id, IsActive = false }, default)).IsSuccess);
        Assert.False(normal.IsActive);
        m.Users.Verify(u => u.BumpPermissionVersionAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), default), Times.Once);
    }
}

public class BumpAfterCommitTests
{
    private static (List<string> Order, Mocks M) Track(Mocks m)
    {
        var order = new List<string>();
        m.UnitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("save")).ReturnsAsync(1);
        m.Users.Setup(u => u.BumpPermissionVersionAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("bump")).ReturnsAsync(1);
        return (order, m);
    }

    [Fact]
    public async Task SetRoleActive_bumps_only_after_save()
    {
        var role = Role(AccessScopeType.Global);
        var (order, m) = Track(new Mocks().As(Actor(1, Keys.RolesWrite)));
        m.Roles.Setup(r => r.GetForUpdateAsync(role.Id, 0, default)).ReturnsAsync(role);
        m.Users.Setup(u => u.GetUserIdsByRoleAsync(role.Id, default)).ReturnsAsync([3]);
        var handler = new SetRoleActiveCommandHandler(m.Roles.Object, m.Users.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

        Assert.True((await handler.Handle(new SetRoleActiveCommand { Id = role.Id, IsActive = false }, default)).IsSuccess);

        Assert.Equal(["save", "bump"], order);
    }

    [Fact]
    public async Task SetRoleActive_failed_save_does_not_bump()
    {
        var role = Role(AccessScopeType.Global);
        var (_, m) = Track(new Mocks().As(Actor(1, Keys.RolesWrite)));
        m.Roles.Setup(r => r.GetForUpdateAsync(role.Id, 0, default)).ReturnsAsync(role);
        m.UnitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("conflict"));
        var handler = new SetRoleActiveCommandHandler(m.Roles.Object, m.Users.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(new SetRoleActiveCommand { Id = role.Id, IsActive = false }, default));

        m.Users.Verify(u => u.BumpPermissionVersionAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static PermissionEntity FreshPermission(string key)
    {
        var p = PermissionEntity.Create(key, "Admin", PermissionKind.Action, key, null, Now);
        p.Id = Permission(key + ".seed").Id + 1000;
        return p;
    }

    private static UpdatePermissionCommandHandler PermissionHandler(Mocks m) =>
        new(m.Permissions.Object, m.Users.Object, m.Read.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

    [Fact]
    public async Task UpdatePermission_deactivation_bumps_only_after_save()
    {
        var permission = FreshPermission("order.test.deactivate");
        var (order, m) = Track(new Mocks());
        m.Permissions.Setup(p => p.GetForUpdateAsync(permission.Id, default)).ReturnsAsync(permission);
        m.Users.Setup(u => u.GetUserIdsByPermissionAsync(permission.Id, default)).ReturnsAsync([4, 5]);
        m.Read.Setup(r => r.GetPermissionAsync(permission.Id, default)).ReturnsAsync(
            new PermissionDetailsDto(permission.Id, permission.Key, "Admin", PermissionKind.Action, "t", null, null, 0, false, Now));

        var result = await PermissionHandler(m).Handle(
            new UpdatePermissionCommand { Id = permission.Id, Title = "عنوان", IsActive = false }, default);

        Assert.True(result.IsSuccess);
        Assert.False(permission.IsActive);
        Assert.Equal(["save", "bump"], order);
    }

    [Fact]
    public async Task UpdatePermission_display_only_change_does_not_bump()
    {
        var permission = FreshPermission("order.test.display");
        var (order, m) = Track(new Mocks());
        m.Permissions.Setup(p => p.GetForUpdateAsync(permission.Id, default)).ReturnsAsync(permission);
        m.Read.Setup(r => r.GetPermissionAsync(permission.Id, default)).ReturnsAsync(
            new PermissionDetailsDto(permission.Id, permission.Key, "Admin", PermissionKind.Action, "t", null, null, 0, true, Now));

        await PermissionHandler(m).Handle(
            new UpdatePermissionCommand { Id = permission.Id, Title = "عنوان تازه", IsActive = true }, default);

        Assert.Equal(["save"], order);
    }
}

public class UpdateAccessMatrixTests
{
    private static UpdateAccessMatrixCommandHandler Handler(Mocks m) =>
        new(m.RoleUpdater, m.Read.Object, m.Current.Object, m.UnitOfWork.Object, m.Clock);

    private static Mocks Setup(string[] actorKeys, params RoleEntity[] roles)
    {
        var m = new Mocks().As(Actor(1, actorKeys));
        foreach (var r in roles)
            m.Roles.Setup(x => x.GetForUpdateAsync(r.Id, 0, default)).ReturnsAsync(r);
        m.Read.Setup(x => x.GetAccessMatrixAsync(It.IsAny<GetAccessMatrixQuery>(), default))
            .ReturnsAsync(new AccessMatrixDto([], []));
        return m;
    }

    private static AccessMatrixRoleInput Item(RoleEntity r, params PermissionEntity[] ps) =>
        new() { RoleId = r.Id, RowVersion = Token(r.RowVersion), PermissionIds = ps.Select(p => p.Id).ToList() };

    [Fact]
    public async Task Saves_all_roles_in_one_transaction()
    {
        var a = Permission("matrix.a");
        var b = Permission("matrix.b");
        var r1 = Role(AccessScopeType.Global, "matrix.a");
        var r2 = Role(AccessScopeType.Branch);
        var m = Setup([Keys.RolesWrite, "matrix.a", "matrix.b"], r1, r2).WithPermissions(a, b);
        m.Users.Setup(u => u.GetUserIdsByRoleAsync(It.IsAny<int>(), default)).ReturnsAsync([5]);

        var result = await Handler(m).Handle(new UpdateAccessMatrixCommand { Roles = [Item(r1, a, b), Item(r2, b)] }, default);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, r1.RolePermissions.Count);
        Assert.Single(r2.RolePermissions);
        m.Users.Verify(u => u.BumpPermissionVersionAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), default), Times.Exactly(2));
        m.UnitOfWork.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Matrix_bumps_only_after_the_single_save()
    {
        var a = Permission("matrix.a");
        var b = Permission("matrix.b");
        var r1 = Role(AccessScopeType.Global);
        var r2 = Role(AccessScopeType.Branch);
        var m = Setup([Keys.RolesWrite, "matrix.a", "matrix.b"], r1, r2).WithPermissions(a, b);
        m.Users.Setup(u => u.GetUserIdsByRoleAsync(It.IsAny<int>(), default)).ReturnsAsync([5]);
        var order = new List<string>();
        m.UnitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("save")).ReturnsAsync(1);
        m.Users.Setup(u => u.BumpPermissionVersionAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .Callback(() => order.Add("bump")).ReturnsAsync(1);

        await Handler(m).Handle(new UpdateAccessMatrixCommand { Roles = [Item(r1, a), Item(r2, b)] }, default);

        Assert.Equal(["save", "bump", "bump"], order);
    }

    [Fact]
    public async Task One_invalid_role_changes_nothing()
    {
        var a = Permission("matrix.a");
        var secret = Permission("matrix.secret");
        var r1 = Role(AccessScopeType.Global);
        var r2 = Role(AccessScopeType.Global);
        var m = Setup([Keys.RolesWrite, "matrix.a"], r1, r2).WithPermissions(a, secret);

        var result = await Handler(m).Handle(new UpdateAccessMatrixCommand { Roles = [Item(r1, a), Item(r2, secret)] }, default);

        Assert.False(result.IsSuccess);
        Assert.Empty(r1.RolePermissions);   // نقش اول هم تغییر نکرد
        m.Users.Verify(u => u.BumpPermissionVersionAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<DateTime>(), default), Times.Never);
        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Duplicate_role_and_stale_rowversion_are_rejected()
    {
        var r1 = Role(AccessScopeType.Global);
        var m = Setup([Keys.RolesWrite], r1).WithPermissions();

        Assert.False((await Handler(m).Handle(new UpdateAccessMatrixCommand { Roles = [Item(r1), Item(r1)] }, default)).IsSuccess);
        var stale = await Handler(m).Handle(new UpdateAccessMatrixCommand
            { Roles = [new AccessMatrixRoleInput { RoleId = r1.Id, RowVersion = "AAAA", PermissionIds = [] }] }, default);
        Assert.Contains(UserManagementResult.ConcurrencyMessage, stale.Message);
        m.VerifyNotSaved();
    }
}
