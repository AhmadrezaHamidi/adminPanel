using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using static IdentityService.Domain.Tests.TestData;

namespace IdentityService.Domain.Tests;

public class PanelUserEntityTests
{
    [Fact]
    public void Create_normalizes_username_and_starts_active_with_version_1()
    {
        var user = PanelUserEntity.Create(5, "  Ali.Rezaei ", "hash", " علی رضایی ", " U1 ", null, 1, Now);

        Assert.Equal("ali.rezaei", user.UserName);
        Assert.Equal("علی رضایی", user.FullName);
        Assert.Equal("U1", user.UserCode);
        Assert.True(user.IsActive);
        Assert.Equal(1, user.PermissionVersion);
    }

    [Theory]
    [InlineData("", "hash")]
    [InlineData("user", " ")]
    public void Create_requires_username_and_hash(string userName, string hash)
    {
        var ex = Assert.Throws<IdentityDomainException>(() =>
            PanelUserEntity.Create(1, userName, hash, "نام", null, null, 1, Now));
        Assert.Equal(IdentityDomainErrors.InvalidUserData, ex.Code);
    }

    [Fact]
    public void Every_access_change_bumps_permission_version()
    {
        var p = Permission("a.b");
        var role = Role(AccessScopeType.Branch, p);
        var user = User();
        var v = user.PermissionVersion;

        user.AssignRole(role, AccessScope.ForBranch("B1"), 2, Now);
        Assert.Equal(++v, user.PermissionVersion);

        user.SetPermissionOverride(p, PermissionEffect.Deny, AccessScope.Global, 2, Now);
        Assert.Equal(++v, user.PermissionVersion);

        user.RemovePermissionOverride(p.Id, AccessScope.Global, 2, Now);
        Assert.Equal(++v, user.PermissionVersion);

        user.RemoveRole(role.Id, AccessScope.ForBranch("B1"), 2, Now);
        Assert.Equal(++v, user.PermissionVersion);

        user.Deactivate(2, Now);
        Assert.Equal(++v, user.PermissionVersion);

        user.ChangePasswordHash("new", 2, Now);
        Assert.Equal(++v, user.PermissionVersion);
        Assert.Equal(2, user.UpdatedByPanelUserId);
        Assert.Equal(Now, user.LastPermissionChangeAt);
    }

    [Fact]
    public void No_op_changes_do_not_bump_version()
    {
        var p = Permission("a.b");
        var user = User();
        user.SetPermissionOverride(p, PermissionEffect.Allow, AccessScope.Global, 1, Now);
        var v = user.PermissionVersion;

        user.SetPermissionOverride(p, PermissionEffect.Allow, AccessScope.Global, 1, Now);  // همان
        user.RemovePermissionOverride(999, AccessScope.Global, 1, Now);                       // ناموجود
        user.RemoveRole(999, AccessScope.Global, 1, Now);                                      // ناموجود
        user.Activate(1, Now);                                                                 // از قبل فعال

        Assert.Equal(v, user.PermissionVersion);
    }

    [Fact]
    public void Changing_override_effect_updates_existing_row()
    {
        var p = Permission("a.b");
        var user = User();
        user.SetPermissionOverride(p, PermissionEffect.Allow, AccessScope.Global, 1, Now);
        user.SetPermissionOverride(p, PermissionEffect.Deny, AccessScope.Global, 1, Now);

        var row = Assert.Single(user.PanelUserPermissions);
        Assert.Equal(PermissionEffect.Deny, row.Effect);
    }

    [Fact]
    public void Override_on_inactive_permission_is_rejected()
    {
        var user = User();
        var ex = Assert.Throws<IdentityDomainException>(() =>
            user.SetPermissionOverride(Permission("x", active: false), PermissionEffect.Allow, AccessScope.Global, 1, Now));
        Assert.Equal(IdentityDomainErrors.PermissionInactive, ex.Code);
    }

    [Fact]
    public void AssignRole_rejects_wrong_scope_inactive_role_and_duplicates()
    {
        var user = User();
        var branchRole = Role(AccessScopeType.Branch);

        Assert.Equal(IdentityDomainErrors.ScopeNotAllowedForRole,
            Assert.Throws<IdentityDomainException>(() => user.AssignRole(branchRole, AccessScope.Global, 1, Now)).Code);

        user.AssignRole(branchRole, AccessScope.ForBranch("B1"), 1, Now);
        Assert.Equal(IdentityDomainErrors.RoleAlreadyAssigned,
            Assert.Throws<IdentityDomainException>(() => user.AssignRole(branchRole, AccessScope.ForBranch("B1"), 1, Now)).Code);

        // همان نقش در شعبهٔ دیگر مجاز است
        user.AssignRole(branchRole, AccessScope.ForBranch("B2"), 1, Now);
        Assert.Equal(2, user.PanelUserRoles.Count);

        branchRole.IsActive = false;
        Assert.Equal(IdentityDomainErrors.RoleInactive,
            Assert.Throws<IdentityDomainException>(() => user.AssignRole(branchRole, AccessScope.ForBranch("B3"), 1, Now)).Code);
    }

    [Fact]
    public void ReplaceRoles_applies_diff_and_bumps_once()
    {
        var r1 = Role(AccessScopeType.Branch);
        var r2 = Role(AccessScopeType.Global);
        var user = User();
        user.AssignRole(r1, AccessScope.ForBranch("B1"), 1, Now);
        var v = user.PermissionVersion;

        user.ReplaceRoles([(r1, AccessScope.ForBranch("B2")), (r2, AccessScope.Global)], 1, Now);

        Assert.Equal(v + 1, user.PermissionVersion);
        Assert.Equal(2, user.PanelUserRoles.Count);
        Assert.DoesNotContain(user.PanelUserRoles, r => r.Scope == AccessScope.ForBranch("B1"));
    }

    [Fact]
    public void ReplaceRoles_with_same_set_does_nothing()
    {
        var r1 = Role(AccessScopeType.Branch);
        var user = User();
        user.AssignRole(r1, AccessScope.ForBranch("B1"), 1, Now);
        var v = user.PermissionVersion;

        user.ReplaceRoles([(r1, AccessScope.ForBranch("B1"))], 1, Now);

        Assert.Equal(v, user.PermissionVersion);
    }

    [Fact]
    public void ReplaceRoles_validates_all_before_changing_anything()
    {
        var ok = Role(AccessScopeType.Branch);
        var bad = Role(AccessScopeType.Company);
        var user = User();

        Assert.Throws<IdentityDomainException>(() =>
            user.ReplaceRoles([(ok, AccessScope.ForBranch("B1")), (bad, AccessScope.Global)], 1, Now));
        Assert.Empty(user.PanelUserRoles);
    }

    [Fact]
    public void Inactive_user_cannot_login()
    {
        var user = User();
        user.EnsureCanLogin();
        user.Deactivate(1, Now);
        Assert.Equal(IdentityDomainErrors.UserInactive,
            Assert.Throws<IdentityDomainException>(user.EnsureCanLogin).Code);
    }
}
