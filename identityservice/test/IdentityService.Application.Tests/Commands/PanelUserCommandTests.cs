using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.CreatePanelUser;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.ResetPanelUserPassword;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.RevokePanelUserSessions;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.SetPanelUserActive;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePanelUser;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePanelUserAssignments;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePanelUserPermissions;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using static IdentityService.Application.Tests.Build;
using static OmidBank.Common.Enums;
using Keys = IdentityService.Domain.Authorization.AdminPermissionKeys;

namespace IdentityService.Application.Tests.Commands;

public class CreatePanelUserTests
{
    private static CreatePanelUserCommandHandler Handler(Mocks m) => new(m.Users.Object, m.Resolver, m.Hasher.Object,
        new DefaultPanelUserPersonFactory(), m.Read.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

    private static CreatePanelUserCommand Command(params RoleAssignmentInput[] assignments) => new()
    {
        UserName = "New.User", Password = "Aa@12345", FullName = "کاربر جدید", UserCode = "U900", Assignments = assignments,
    };

    [Fact]
    public async Task Requires_assign_permission()
    {
        var m = new Mocks().As(Actor(1, Keys.UsersWrite));
        var result = await Handler(m).Handle(Command(), default);

        Assert.Equal(EResponseStatusCode.BadRequest, result.StatusCode);
        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Rejects_duplicate_username_and_usercode()
    {
        var m = new Mocks().As(Actor(1, Keys.UsersWrite, Keys.UsersAssign));
        m.Users.Setup(u => u.UserNameExistsAsync("New.User", null, default)).ReturnsAsync(true);
        Assert.False((await Handler(m).Handle(Command(), default)).IsSuccess);

        m.Users.Setup(u => u.UserNameExistsAsync("New.User", null, default)).ReturnsAsync(false);
        m.Users.Setup(u => u.UserCodeExistsAsync("U900", null, default)).ReturnsAsync(true);
        Assert.False((await Handler(m).Handle(Command(), default)).IsSuccess);

        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Cannot_assign_role_with_permissions_actor_lacks()
    {
        var role = Role(AccessScopeType.Global, "facility.loans.approve");
        var m = new Mocks().As(Actor(1, Keys.UsersWrite, Keys.UsersAssign)).WithRoles(role);

        var result = await Handler(m).Handle(Command(new RoleAssignmentInput { RoleId = role.Id, Scope = Scope(AccessScope.Global) }), default);

        Assert.False(result.IsSuccess);
        Assert.Contains("facility.loans.approve", result.Message);
        m.Users.Verify(u => u.AddAsync(It.IsAny<PanelUserEntity>(), default), Times.Never);
    }

    [Fact]
    public async Task Creates_user_with_hashed_password_and_scoped_role()
    {
        var role = Role(AccessScopeType.Branch, "facility.requests.read");
        var m = new Mocks().As(Actor(1, Keys.UsersWrite, Keys.UsersAssign, "facility.requests.read")).WithRoles(role);
        PanelUserEntity added = null;
        m.Users.Setup(u => u.AddAsync(It.IsAny<PanelUserEntity>(), default)).Callback<PanelUserEntity, CancellationToken>((u, _) => added = u);

        var result = await Handler(m).Handle(Command(new RoleAssignmentInput { RoleId = role.Id, Scope = Scope(AccessScope.ForBranch("B1")) }), default);

        Assert.True(result.IsSuccess);
        Assert.NotNull(added);
        Assert.Equal("new.user", added.UserName);
        Assert.Equal("H:Aa@12345", added.PasswordHash);
        Assert.NotNull(added.Person);
        var assignment = Assert.Single(added.PanelUserRoles);
        Assert.Equal(AccessScope.ForBranch("B1"), assignment.Scope);
        m.Audit.Verify(a => a.RecordAsync(SecurityAuditActions.UserCreated, "PanelUser", It.IsAny<string>(), null,
            It.IsAny<object>(), default, null), Times.Once);
        m.VerifySaved();
    }
}

public class SetPanelUserActiveTests
{
    private static SetPanelUserActiveCommandHandler Handler(Mocks m) =>
        new(m.Users.Object, m.LastAdmin, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

    [Fact]
    public async Task Cannot_deactivate_self()
    {
        var m = new Mocks().As(Actor(1, Keys.UsersWrite));
        var result = await Handler(m).Handle(new SetPanelUserActiveCommand { Id = 1, IsActive = false }, default);
        Assert.False(result.IsSuccess);
        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Unknown_user_is_not_found()
    {
        var m = new Mocks().As(Actor(1, Keys.UsersWrite));
        var result = await Handler(m).Handle(new SetPanelUserActiveCommand { Id = 99, IsActive = false }, default);
        Assert.Equal(EResponseStatusCode.ItemIsNotFound, result.StatusCode);
    }

    [Fact]
    public async Task Cannot_deactivate_last_admin()
    {
        var admin = User(2, (Role(AccessScopeType.Global, Keys.UsersAssign), AccessScope.Global));
        var m = new Mocks().As(Actor(1, Keys.UsersWrite)).WithUser(admin).OtherGlobalAdmins(0);

        var result = await Handler(m).Handle(new SetPanelUserActiveCommand { Id = 2, IsActive = false }, default);

        Assert.Equal(LastAdminGuard.Message, result.Message);
        Assert.True(admin.IsActive);
        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Deactivation_bumps_version_so_sessions_die()
    {
        var target = User(2);
        var version = target.PermissionVersion;
        var m = new Mocks().As(Actor(1, Keys.UsersWrite)).WithUser(target).OtherGlobalAdmins(0);

        var result = await Handler(m).Handle(new SetPanelUserActiveCommand { Id = 2, IsActive = false }, default);

        Assert.True(result.IsSuccess);
        Assert.False(target.IsActive);
        Assert.Equal(version + 1, target.PermissionVersion);
        m.VerifySaved();
    }

    [Fact]
    public async Task Same_state_is_a_no_op()
    {
        var m = new Mocks().As(Actor(1, Keys.UsersWrite)).WithUser(User(2));
        Assert.True((await Handler(m).Handle(new SetPanelUserActiveCommand { Id = 2, IsActive = true }, default)).IsSuccess);
        m.VerifyNotSaved();
    }
}

public class UpdatePanelUserTests
{
    [Fact]
    public async Task Stale_rowversion_is_conflict_and_usercode_must_be_unique()
    {
        var target = User(2);
        var m = new Mocks().As(Actor(1, Keys.UsersWrite)).WithUser(target);
        var handler = new UpdatePanelUserCommandHandler(m.Users.Object, m.Read.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

        var stale = await handler.Handle(new UpdatePanelUserCommand { Id = 2, FullName = "نام", UserCode = "U2", RowVersion = "AAAA" }, default);
        Assert.Equal(UserManagementResult.ConcurrencyMessage, stale.Message);

        m.Users.Setup(u => u.UserCodeExistsAsync("DUP", 2, default)).ReturnsAsync(true);
        var dup = await handler.Handle(new UpdatePanelUserCommand { Id = 2, FullName = "نام", UserCode = "DUP", RowVersion = Token(target.RowVersion) }, default);
        Assert.False(dup.IsSuccess);
        m.VerifyNotSaved();

        var ok = await handler.Handle(new UpdatePanelUserCommand { Id = 2, FullName = "نام تازه", UserCode = "U22", RowVersion = Token(target.RowVersion) }, default);
        Assert.True(ok.IsSuccess);
        Assert.Equal("نام تازه", target.FullName);
        m.VerifySaved();
    }
}

public class UpdatePanelUserAssignmentsTests
{
    private static UpdatePanelUserAssignmentsCommandHandler Handler(Mocks m) => new(m.Users.Object, m.Resolver, m.LastAdmin,
        m.Read.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

    [Fact]
    public async Task Branch_manager_cannot_assign_in_other_branch()
    {
        var role = Role(AccessScopeType.Branch, "facility.requests.read");
        var actor = ActorFrom(User(1, (Role(AccessScopeType.Global, Keys.UsersAssign), AccessScope.Global),
            (Role(AccessScopeType.Branch, "facility.requests.read"), AccessScope.ForBranch("B1"))));
        var target = User(2);
        var m = new Mocks().As(actor).WithUser(target).WithRoles(role);

        var result = await Handler(m).Handle(new UpdatePanelUserAssignmentsCommand
        {
            Id = 2, RowVersion = Token(target.RowVersion),
            Assignments = [new RoleAssignmentInput { RoleId = role.Id, Scope = Scope(AccessScope.ForBranch("B2")) }],
        }, default);

        Assert.False(result.IsSuccess);
        Assert.Empty(target.PanelUserRoles);
        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Replacing_assignments_bumps_version()
    {
        var role = Role(AccessScopeType.Branch, "facility.requests.read");
        var actor = Actor(1, Keys.UsersAssign, "facility.requests.read");
        var target = User(2);
        var version = target.PermissionVersion;
        var m = new Mocks().As(actor).WithUser(target).WithRoles(role);

        var result = await Handler(m).Handle(new UpdatePanelUserAssignmentsCommand
        {
            Id = 2, RowVersion = Token(target.RowVersion),
            Assignments = [new RoleAssignmentInput { RoleId = role.Id, Scope = Scope(AccessScope.ForBranch("B7")) }],
        }, default);

        Assert.True(result.IsSuccess);
        Assert.Equal(AccessScope.ForBranch("B7"), Assert.Single(target.PanelUserRoles).Scope);
        Assert.True(target.PermissionVersion > version);
        m.VerifySaved();
    }

    [Fact]
    public async Task Removing_admin_role_from_last_admin_is_rejected()
    {
        var adminRole = Role(AccessScopeType.Global, Keys.UsersAssign);
        var target = User(2, (adminRole, AccessScope.Global));
        var m = new Mocks().As(Actor(1, Keys.UsersAssign)).WithUser(target).OtherGlobalAdmins(0);

        var result = await Handler(m).Handle(new UpdatePanelUserAssignmentsCommand
        {
            Id = 2, RowVersion = Token(target.RowVersion), Assignments = [],
        }, default);

        Assert.Equal(LastAdminGuard.Message, result.Message);
        m.VerifyNotSaved();
    }
}

public class UpdatePanelUserPermissionsTests
{
    private static UpdatePanelUserPermissionsCommandHandler Handler(Mocks m) => new(m.Users.Object, m.Permissions.Object,
        m.LastAdmin, m.Read.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

    [Fact]
    public async Task Allow_requires_actor_to_hold_permission_but_deny_does_not()
    {
        var p = Permission("facility.reports.export");
        var target = User(2);
        var m = new Mocks().As(Actor(1, Keys.UsersAssign)).WithUser(target).WithPermissions(p);

        var allow = await Handler(m).Handle(new UpdatePanelUserPermissionsCommand
        {
            Id = 2, RowVersion = Token(target.RowVersion),
            Overrides = [new PermissionOverrideInput { PermissionId = p.Id, Effect = PermissionEffect.Allow, Scope = Scope(AccessScope.Global) }],
        }, default);
        Assert.False(allow.IsSuccess);
        Assert.Empty(target.PanelUserPermissions);

        var deny = await Handler(m).Handle(new UpdatePanelUserPermissionsCommand
        {
            Id = 2, RowVersion = Token(target.RowVersion),
            Overrides = [new PermissionOverrideInput { PermissionId = p.Id, Effect = PermissionEffect.Deny, Scope = Scope(AccessScope.Global) }],
        }, default);
        Assert.True(deny.IsSuccess);
        Assert.Equal(PermissionEffect.Deny, Assert.Single(target.PanelUserPermissions).Effect);
        m.VerifySaved();
    }

    [Fact]
    public async Task Duplicate_override_and_invalid_scope_are_rejected()
    {
        var p = Permission("facility.reports.export");
        var target = User(2);
        var m = new Mocks().As(Actor(1, Keys.UsersAssign, p.Key)).WithUser(target).WithPermissions(p);
        var item = new PermissionOverrideInput { PermissionId = p.Id, Effect = PermissionEffect.Deny, Scope = Scope(AccessScope.Global) };

        Assert.False((await Handler(m).Handle(new UpdatePanelUserPermissionsCommand
            { Id = 2, RowVersion = Token(target.RowVersion), Overrides = [item, item] }, default)).IsSuccess);

        Assert.False((await Handler(m).Handle(new UpdatePanelUserPermissionsCommand
        {
            Id = 2, RowVersion = Token(target.RowVersion),
            Overrides = [item with { Scope = new ScopeInput { ScopeType = AccessScopeType.Branch, ScopeId = null } }],
        }, default)).IsSuccess);

        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Denying_assign_to_last_admin_is_rejected()
    {
        var assign = Permission(Keys.UsersAssign);
        var target = User(2, (Role(AccessScopeType.Global, Keys.UsersAssign), AccessScope.Global));
        var m = new Mocks().As(Actor(1, Keys.UsersAssign)).WithUser(target).WithPermissions(assign).OtherGlobalAdmins(0);

        var result = await Handler(m).Handle(new UpdatePanelUserPermissionsCommand
        {
            Id = 2, RowVersion = Token(target.RowVersion),
            Overrides = [new PermissionOverrideInput { PermissionId = assign.Id, Effect = PermissionEffect.Deny, Scope = Scope(AccessScope.Global) }],
        }, default);

        Assert.Equal(LastAdminGuard.Message, result.Message);
        m.VerifyNotSaved();
    }
}

public class ResetAndRevokeTests
{
    private static ResetPanelUserPasswordCommandHandler Reset(Mocks m) =>
        new(m.Users.Object, m.Hasher.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

    [Fact]
    public async Task Reset_own_password_is_rejected()
    {
        var m = new Mocks().As(Actor(1, Keys.UsersResetPassword));
        Assert.False((await Reset(m).Handle(new ResetPanelUserPasswordCommand { Id = 1, NewPassword = "Aa@12345" }, default)).IsSuccess);
    }

    [Fact]
    public async Task Cannot_reset_password_of_stronger_user()
    {
        var admin = User(2, (Role(AccessScopeType.Global, Keys.UsersAssign, Keys.UsersWrite), AccessScope.Global));
        var m = new Mocks().As(Actor(1, Keys.UsersResetPassword)).WithUser(admin);

        var result = await Reset(m).Handle(new ResetPanelUserPasswordCommand { Id = 2, NewPassword = "Aa@12345" }, default);

        Assert.False(result.IsSuccess);
        Assert.Equal("H:Old#Pass1", admin.PasswordHash);
        m.VerifyNotSaved();
    }

    [Fact]
    public async Task Reset_changes_hash_and_kills_sessions()
    {
        var target = User(2, (Role(AccessScopeType.Branch, "facility.requests.read"), AccessScope.ForBranch("B1")));
        var version = target.PermissionVersion;
        var m = new Mocks().As(Actor(1, Keys.UsersResetPassword, "facility.requests.read")).WithUser(target);

        var result = await Reset(m).Handle(new ResetPanelUserPasswordCommand { Id = 2, NewPassword = "Aa@12345" }, default);

        Assert.True(result.IsSuccess);
        Assert.Equal("H:Aa@12345", target.PasswordHash);
        Assert.Equal(version + 1, target.PermissionVersion);
        m.VerifySaved();
    }

    [Fact]
    public async Task Revoke_bumps_version()
    {
        var target = User(2);
        var version = target.PermissionVersion;
        var m = new Mocks().As(Actor(1, Keys.UsersRevokeSessions)).WithUser(target);

        var result = await new RevokePanelUserSessionsCommandHandler(m.Users.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock)
            .Handle(new RevokePanelUserSessionsCommand(2), default);

        Assert.True(result.IsSuccess);
        Assert.Equal(version + 1, target.PermissionVersion);
    }
}

public class PanelUserBranchTests
{
    [Fact]
    public async Task Create_and_update_store_branch_profile_without_bumping_version()
    {
        var target = User(2);
        var version = target.PermissionVersion;
        var m = new Mocks().As(Actor(1, Keys.UsersWrite)).WithUser(target);
        var handler = new UpdatePanelUserCommandHandler(m.Users.Object, m.Read.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

        var result = await handler.Handle(new UpdatePanelUserCommand
        {
            Id = 2, FullName = "نام", UserCode = "U2", BranchCode = " 150002 ", BranchName = "شعبه بازار تهران",
            RowVersion = Token(target.RowVersion),
        }, default);

        Assert.True(result.IsSuccess);
        Assert.Equal("150002", target.BranchCode);
        Assert.Equal("شعبه بازار تهران", target.BranchName);
        Assert.Equal(version, target.PermissionVersion);   // پروفایل است، نه دسترسی
    }
}
