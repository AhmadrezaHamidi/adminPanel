using IdentityService.Application.Common;
using IdentityService.Application.Contracts.UserManagement;
using static IdentityService.AdminPanel.Tests.TestData;

namespace IdentityService.AdminPanel.Tests;

/// <summary>
/// قواعد کاربر و نقش: نسخهٔ دسترسی (ابطال نشست)، دامنهٔ مجاز نقش، نقش سیستمی، ضد ارتقای دسترسی، حفاظت آخرین ادمین.
/// </summary>
public class UserAndRoleRuleTests
{
    // ── ابطال نشست: هر تغییر مؤثر بر دسترسی PermissionVersion را +۱ می‌کند ──

    [Fact]
    public void R_V1_assigning_or_removing_a_role_invalidates_sessions()
    {
        var role = Role("branch_user", AccessScopeType.Branch, Permission("facility.companies.view"));
        var user = User();
        var v = user.PermissionVersion;

        user.AssignRole(role, AccessScope.ForBranch("150002"), Actor, Now);
        Assert.Equal(v + 1, user.PermissionVersion);

        user.RemoveRole(role.Id, AccessScope.ForBranch("150002"), Actor, Now);
        Assert.Equal(v + 2, user.PermissionVersion);

        user.RemoveRole(role.Id, AccessScope.ForBranch("150002"), Actor, Now);   // نبود ← تغییری نیست
        Assert.Equal(v + 2, user.PermissionVersion);
    }

    [Fact]
    public void R_V2_replacing_roles_with_the_same_set_keeps_the_version()
    {
        var role = Role("branch_user", AccessScopeType.Branch);
        var user = UserWith(role, AccessScope.ForBranch("150002"));
        var v = user.PermissionVersion;

        user.ReplaceRoles([(role, AccessScope.ForBranch("150002"))], Actor, Now);
        Assert.Equal(v, user.PermissionVersion);

        user.ReplaceRoles([(role, AccessScope.ForBranch("150003"))], Actor, Now);
        Assert.Equal(v + 1, user.PermissionVersion);
        Assert.Equal("150003", Assert.Single(user.PanelUserRoles).ScopeId);
    }

    [Fact]
    public void R_V3_deactivate_password_change_and_override_invalidate_sessions_but_profile_does_not()
    {
        var view = Permission("facility.companies.view");
        var user = User();
        var v = user.PermissionVersion;

        user.SetBranch("150002", "شعبه بازار", Actor, Now);
        user.UpdateProfile("نام جدید", "U1", null, Actor, Now);
        Assert.Equal(v, user.PermissionVersion);

        user.ChangePasswordHash("new-hash", Actor, Now);
        Assert.Equal(v + 1, user.PermissionVersion);

        user.SetPermissionOverride(view, PermissionEffect.Allow, AccessScope.Global, Actor, Now);
        user.SetPermissionOverride(view, PermissionEffect.Allow, AccessScope.Global, Actor, Now);   // همان ← بی‌اثر
        Assert.Equal(v + 2, user.PermissionVersion);
        user.SetPermissionOverride(view, PermissionEffect.Deny, AccessScope.Global, Actor, Now);    // عوض شد
        Assert.Equal(v + 3, user.PermissionVersion);

        user.Deactivate(Actor, Now);
        user.Deactivate(Actor, Now);                                                                // دوباره ← بی‌اثر
        Assert.Equal(v + 4, user.PermissionVersion);
        Assert.Equal(Now, user.LastPermissionChangeAt);
    }

    [Fact]
    public void R_U1_inactive_user_cannot_log_in_and_user_name_is_normalized()
    {
        var user = PanelUserEntity.Create(1, "  Test.Admin ", "hash", "مدیر", null, null, Actor, Now);
        Assert.Equal("test.admin", user.UserName);
        user.EnsureCanLogin();

        user.Deactivate(Actor, Now);
        Throws(user.EnsureCanLogin, IdentityDomainErrors.UserInactive);
        Throws(() => PanelUserEntity.Create(1, " ", "hash", "x", null, null, Actor, Now), IdentityDomainErrors.InvalidUserData);
        Throws(() => user.ChangePasswordHash("", Actor, Now), IdentityDomainErrors.InvalidUserData);
    }

    // ── دامنهٔ مجاز نقش ──

    [Fact]
    public void R_R1_role_is_assignable_only_with_its_allowed_scope_type()
    {
        var branchRole = Role("branch_user", AccessScopeType.Branch);
        var companyRole = Role("company_hr", AccessScopeType.Company);
        var user = User();

        Throws(() => user.AssignRole(branchRole, AccessScope.Global, Actor, Now), IdentityDomainErrors.ScopeNotAllowedForRole);
        Throws(() => user.AssignRole(companyRole, AccessScope.ForBranch("150002"), Actor, Now), IdentityDomainErrors.ScopeNotAllowedForRole);
        user.AssignRole(companyRole, AccessScope.ForCompany("1"), Actor, Now);
        Throws(() => user.AssignRole(companyRole, AccessScope.ForCompany("1"), Actor, Now), IdentityDomainErrors.RoleAlreadyAssigned);
        Throws(() => user.ReplaceRoles([(branchRole, AccessScope.ForCompany("1"))], Actor, Now), IdentityDomainErrors.ScopeNotAllowedForRole);
    }

    [Fact]
    public void R_R2_inactive_role_cannot_be_assigned_and_inactive_permission_cannot_be_granted()
    {
        var role = Role("custom", AccessScopeType.Global);
        role.Deactivate(Actor, Now);
        Throws(() => User().AssignRole(role, AccessScope.Global, Actor, Now), IdentityDomainErrors.RoleInactive);

        var off = Permission("facility.audit.restore", active: false);
        Throws(() => User().SetPermissionOverride(off, PermissionEffect.Allow, AccessScope.Global, Actor, Now), IdentityDomainErrors.PermissionInactive);
        Throws(() => Role("r", AccessScopeType.Global).SetPermissions([off], Actor, Now), IdentityDomainErrors.PermissionInactive);
    }

    [Fact]
    public void R_R3_system_roles_cannot_be_deactivated_or_change_scope()
    {
        var admin = SystemRole("admin", AccessScopeType.Global);
        Throws(() => admin.Deactivate(Actor, Now), IdentityDomainErrors.SystemRoleProtected);
        Throws(() => admin.ChangeAllowedScopeType(AccessScopeType.Branch, Actor, Now), IdentityDomainErrors.SystemRoleProtected);
    }

    [Fact]
    public void R_R4_scope_type_of_an_assigned_role_cannot_change()
    {
        var role = Role("custom", AccessScopeType.Branch);
        role.PanelUserRoles.Add(new PanelUserRoleEntity { RoleId = role.Id, Role = role, ScopeType = AccessScopeType.Branch, ScopeId = "150002" });
        Throws(() => role.ChangeAllowedScopeType(AccessScopeType.Company, Actor, Now), IdentityDomainErrors.InvalidScope);

        var free = Role("free", AccessScopeType.Branch);
        free.ChangeAllowedScopeType(AccessScopeType.Company, Actor, Now);
        Assert.Equal(AccessScopeType.Company, free.AllowedScopeType);
    }

    [Fact]
    public void R_R5_set_permissions_reports_whether_anything_changed()
    {
        var a = Permission("facility.loans.view");
        var b = Permission("facility.loans.create");
        var role = Role("custom", AccessScopeType.Company, a);

        Assert.False(role.SetPermissions([a], Actor, Now));
        Assert.True(role.SetPermissions([a, b], Actor, Now));
        Assert.True(role.SetPermissions([b], Actor, Now));
        Assert.Equal(new[] { b.Id }, role.RolePermissions.Select(rp => rp.PermissionId).ToArray());
        Assert.True(role.SetPermissions([], Actor, Now));
        Assert.Empty(role.RolePermissions);
    }

    // ── ضد ارتقای دسترسی (GrantGuard) ──

    [Fact]
    public void R_G1_branch_user_can_grant_only_what_they_have_in_their_own_branch()
    {
        var view = Permission("facility.companies.view");
        var actor = EffectivePermissions.Build(UserWith(Role("branch_user", AccessScopeType.Branch, view), AccessScope.ForBranch("150002")));

        Assert.Null(GrantGuard.FindUngrantable(actor, [view.Key], AccessScope.ForBranch("150002")));
        Assert.Equal(view.Key, GrantGuard.FindUngrantable(actor, [view.Key], AccessScope.ForBranch("150003")));
        Assert.Equal(view.Key, GrantGuard.FindUngrantable(actor, [view.Key], AccessScope.Global));
        Assert.Equal("facility.companies.delete", GrantGuard.FindUngrantable(actor, [view.Key, "facility.companies.delete"], AccessScope.ForBranch("150002")));
    }

    [Fact]
    public void R_G2_global_admin_can_grant_in_any_scope()
    {
        var view = Permission("facility.companies.view");
        var actor = EffectivePermissions.Build(UserWith(Role("admin", AccessScopeType.Global, view), AccessScope.Global));

        Assert.Null(GrantGuard.FindUngrantable(actor, [view.Key], AccessScope.Global));
        Assert.Null(GrantGuard.FindUngrantable(actor, [view.Key], AccessScope.ForBranch("150003")));
        Assert.Null(GrantGuard.FindUngrantable(actor, [view.Key], AccessScope.ForCompany("1")));
    }

    [Fact]
    public void R_G3_reset_password_is_blocked_when_the_target_is_stronger_than_the_actor()
    {
        var view = Permission("facility.companies.view");
        var delete = Permission("facility.companies.delete");
        var branch = EffectivePermissions.Build(UserWith(Role("branch_user", AccessScopeType.Branch, view), AccessScope.ForBranch("150002")));
        var admin = EffectivePermissions.Build(UserWith(Role("admin", AccessScopeType.Global, view, delete), AccessScope.Global));

        Assert.NotNull(GrantGuard.FindUncoveredGrant(branch, admin));
        Assert.Null(GrantGuard.FindUncoveredGrant(admin, branch));
    }

    // ── حفاظت آخرین ادمین ──

    [Fact]
    public void R_L1_only_an_active_user_with_global_assign_counts_as_admin()
    {
        var assign = Permission(AdminPermissionKeys.UsersAssign);
        Assert.True(LastAdminGuard.HoldsGlobally(UserWith(Role("admin", AccessScopeType.Global, assign), AccessScope.Global)));
        Assert.False(LastAdminGuard.HoldsGlobally(UserWith(Role("branch_user", AccessScopeType.Branch, assign), AccessScope.ForBranch("150002"))));

        var inactive = UserWith(Role("admin", AccessScopeType.Global, assign), AccessScope.Global);
        inactive.Deactivate(Actor, Now);
        Assert.False(LastAdminGuard.HoldsGlobally(inactive));
    }

    // ── هم‌زمانی ──

    [Fact]
    public void R_C1_row_version_must_match_what_the_form_loaded()
    {
        var current = new byte[] { 0, 0, 0, 0, 0, 0, 7, 209 };
        Assert.True(RowVersionGuard.Matches(current, RowVersionConverter.ToToken(current)));
        Assert.False(RowVersionGuard.Matches(current, RowVersionConverter.ToToken(new byte[] { 0, 0, 0, 0, 0, 0, 7, 210 })));
        Assert.False(RowVersionGuard.Matches(current, null));
        Assert.False(RowVersionGuard.Matches(current, "not-base64!"));
        Assert.True(RowVersionGuard.Matches(null, null));   // قبل از اجرای 02 هنوز RowVersion نیست
    }
}
