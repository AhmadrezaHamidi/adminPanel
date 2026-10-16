using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using static IdentityService.Application.Tests.Build;

namespace IdentityService.Application.Tests.Common;

public class GrantGuardTests
{
    [Fact]
    public void Branch_actor_can_grant_only_in_own_branch()
    {
        var actor = ActorFrom(User(1, (Role(AccessScopeType.Branch, "k"), AccessScope.ForBranch("B1")))).Permissions;

        Assert.Null(GrantGuard.FindUngrantable(actor, ["k"], AccessScope.ForBranch("B1")));
        Assert.Equal("k", GrantGuard.FindUngrantable(actor, ["k"], AccessScope.ForBranch("B2")));
        Assert.Equal("k", GrantGuard.FindUngrantable(actor, ["k"], AccessScope.Global));
    }

    [Fact]
    public void Global_actor_can_grant_in_any_scope()
    {
        var actor = Actor(1, "k").Permissions;

        Assert.Null(GrantGuard.FindUngrantable(actor, ["k"], AccessScope.Global));
        Assert.Null(GrantGuard.FindUngrantable(actor, ["k"], AccessScope.ForCompany("C1")));
        Assert.Equal("other", GrantGuard.FindUngrantable(actor, ["k", "other"], AccessScope.Global));
    }

    [Fact]
    public void FindUncoveredGrant_detects_stronger_target()
    {
        var actor = Actor(1, "a").Permissions;
        var weaker = ActorFrom(User(2, (Role(AccessScopeType.Branch, "a"), AccessScope.ForBranch("B1")))).Permissions;
        var stronger = Actor(3, "a", "b").Permissions;

        Assert.Null(GrantGuard.FindUncoveredGrant(actor, weaker));
        Assert.StartsWith("b", GrantGuard.FindUncoveredGrant(actor, stronger));
    }
}

public class RowVersionGuardTests
{
    [Fact]
    public void Matches_compares_base64_token()
    {
        byte[] current = [1, 2, 3];
        Assert.True(RowVersionGuard.Matches(current, Convert.ToBase64String(current)));
        Assert.False(RowVersionGuard.Matches(current, Convert.ToBase64String(new byte[] { 1, 2, 4 })));
        Assert.False(RowVersionGuard.Matches(current, null));
        Assert.False(RowVersionGuard.Matches(current, "not-base64!"));
    }

    [Fact]
    public void Records_without_rowversion_are_not_checked()
    {
        Assert.True(RowVersionGuard.Matches(null, "anything"));
        Assert.True(RowVersionGuard.Matches([], null));
    }
}

public class AssignmentResolverTests
{
    private static RoleAssignmentInput Input(int roleId, AccessScope scope) => new() { RoleId = roleId, Scope = Scope(scope) };

    [Fact]
    public async Task Missing_role_is_reported()
    {
        var m = new Mocks();
        var result = await m.Resolver.ResolveAsync([Input(404, AccessScope.Global)], Actor(1).Permissions, [], default);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public async Task Wrong_scope_type_and_duplicates_are_rejected()
    {
        var role = Role(AccessScopeType.Branch);
        var m = new Mocks().WithRoles(role);
        var actor = Actor(1).Permissions;

        Assert.NotNull((await m.Resolver.ResolveAsync([Input(role.Id, AccessScope.Global)], actor, [], default)).Error);
        Assert.NotNull((await m.Resolver.ResolveAsync(
            [Input(role.Id, AccessScope.ForBranch("B1")), Input(role.Id, AccessScope.ForBranch("B1"))], actor, [], default)).Error);
    }

    [Fact]
    public async Task New_assignment_requires_actor_to_hold_role_permissions_in_scope()
    {
        var role = Role(AccessScopeType.Branch, "facility.approve");
        var m = new Mocks().WithRoles(role);
        var actor = ActorFrom(User(1, (Role(AccessScopeType.Branch, "facility.approve"), AccessScope.ForBranch("B1")))).Permissions;

        Assert.Null((await m.Resolver.ResolveAsync([Input(role.Id, AccessScope.ForBranch("B1"))], actor, [], default)).Error);
        Assert.Contains("facility.approve",
            (await m.Resolver.ResolveAsync([Input(role.Id, AccessScope.ForBranch("B2"))], actor, [], default)).Error);
    }

    [Fact]
    public async Task Existing_assignment_is_kept_without_anti_escalation_check()
    {
        var role = Role(AccessScopeType.Global, "super.key");
        var m = new Mocks().WithRoles(role);

        var result = await m.Resolver.ResolveAsync([Input(role.Id, AccessScope.Global)], Actor(1).Permissions,
            [(role.Id, AccessScope.Global)], default);

        Assert.Null(result.Error);
        Assert.Single(result.Assignments);
    }
}

public class LastAdminGuardTests
{
    [Theory]
    [InlineData(true, false, 0, true)]    // آخرین ادمین مجوزش را از دست می‌دهد → رد
    [InlineData(true, false, 1, false)]   // ادمین دیگری هست
    [InlineData(true, true, 0, false)]    // هنوز دارد
    [InlineData(false, false, 0, false)]  // از اول نداشت
    public async Task WouldRemoveLastAdmin(bool before, bool after, int others, bool expected)
    {
        var m = new Mocks().OtherGlobalAdmins(others);
        Assert.Equal(expected, await m.LastAdmin.WouldRemoveLastAdminAsync(1, before, after, default));
    }

    [Fact]
    public void HoldsGlobally_requires_global_scope_and_active_user()
    {
        var global = User(1, (Role(AccessScopeType.Global, AdminPermissionKeys.UsersAssign), AccessScope.Global));
        var branch = User(2, (Role(AccessScopeType.Branch, AdminPermissionKeys.UsersAssign), AccessScope.ForBranch("B1")));

        Assert.True(LastAdminGuard.HoldsGlobally(global));
        Assert.False(LastAdminGuard.HoldsGlobally(branch));
        global.Deactivate(1, Now);
        Assert.False(LastAdminGuard.HoldsGlobally(global));
    }
}
