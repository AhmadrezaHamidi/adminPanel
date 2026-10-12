using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.CreateRole;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.SetRoleActive;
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
    private static UpdateRolePermissionsCommandHandler Handler(Mocks m) => new(m.Roles.Object, m.Permissions.Object,
        m.Users.Object, m.Read.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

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

        Assert.Equal(LastAdminGuard.Message, result.Message);
        Assert.Single(role.RolePermissions);
    }

    [Fact]
    public async Task Stale_rowversion_is_conflict()
    {
        var role = Role(AccessScopeType.Global);
        var m = Setup(role, Keys.RolesWrite);

        var result = await Handler(m).Handle(new UpdateRolePermissionsCommand { Id = role.Id, RowVersion = "AAAA", PermissionIds = [] }, default);

        Assert.Equal(UserManagementResult.ConcurrencyMessage, result.Message);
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
