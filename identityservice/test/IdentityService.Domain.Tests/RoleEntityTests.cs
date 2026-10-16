using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using static IdentityService.Domain.Tests.TestData;

namespace IdentityService.Domain.Tests;

public class RoleEntityTests
{
    [Fact]
    public void SetPermissions_reports_change_only_when_set_differs()
    {
        var a = Permission("a");
        var b = Permission("b");
        var role = Role(AccessScopeType.Global, a);

        Assert.False(role.SetPermissions([a], 1, Now));
        Assert.True(role.SetPermissions([a, b], 1, Now));
        Assert.Equal(2, role.RolePermissions.Count);
        Assert.True(role.SetPermissions([b], 1, Now));
        Assert.Equal(b.Id, Assert.Single(role.RolePermissions).PermissionId);
        Assert.True(role.SetPermissions([], 1, Now));
        Assert.Empty(role.RolePermissions);
    }

    [Fact]
    public void SetPermissions_replacing_one_with_another_is_a_change()
    {
        var a = Permission("a");
        var b = Permission("b");
        var role = Role(AccessScopeType.Global, a);

        Assert.True(role.SetPermissions([b], 1, Now));
    }

    [Fact]
    public void SetPermissions_rejects_inactive_permission()
    {
        var role = Role(AccessScopeType.Global);
        var ex = Assert.Throws<IdentityDomainException>(() => role.SetPermissions([Permission("x", active: false)], 1, Now));
        Assert.Equal(IdentityDomainErrors.PermissionInactive, ex.Code);
    }

    [Fact]
    public void System_role_cannot_be_deactivated_or_rescoped()
    {
        var role = Role(AccessScopeType.Global);
        role.IsSystem = true;

        Assert.Equal(IdentityDomainErrors.SystemRoleProtected,
            Assert.Throws<IdentityDomainException>(() => role.Deactivate(1, Now)).Code);
        Assert.Equal(IdentityDomainErrors.SystemRoleProtected,
            Assert.Throws<IdentityDomainException>(() => role.ChangeAllowedScopeType(AccessScopeType.Branch, 1, Now)).Code);
    }

    [Fact]
    public void Scope_type_cannot_change_while_role_is_assigned()
    {
        var role = Role(AccessScopeType.Branch);
        User().AssignRole(role, AccessScope.ForBranch("B1"), 1, Now);
        role.PanelUserRoles.Add(new PanelUserRoleEntity { RoleId = role.Id, ScopeType = AccessScopeType.Branch, ScopeId = "B1" });

        Assert.Throws<IdentityDomainException>(() => role.ChangeAllowedScopeType(AccessScopeType.Company, 1, Now));
        role.ChangeAllowedScopeType(AccessScopeType.Branch, 1, Now);   // همان دامنه مشکلی ندارد
    }

    [Fact]
    public void Create_trims_titles_and_is_active_non_system()
    {
        var role = RoleEntity.Create(1, " Approver ", " تأییدکننده ", null, AccessScopeType.Company, 7, Now);

        Assert.Equal("Approver", role.Title);
        Assert.Equal("تأییدکننده", role.PersianTitle);
        Assert.True(role.IsActive);
        Assert.False(role.IsSystem);
        Assert.Equal(7, role.CreatedByPanelUserId);
    }

    [Fact]
    public void Permission_key_is_normalized_and_required()
    {
        Assert.Equal("admin.users.read", PermissionEntity.Create(" Admin.Users.Read ", "Admin", PermissionKind.View, "t", null, Now).Key);
        Assert.Throws<IdentityDomainException>(() => PermissionEntity.Create(" ", "Admin", PermissionKind.View, "t", null, Now));
    }
}
