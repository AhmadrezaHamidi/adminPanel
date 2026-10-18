using IdentityService.Application.Common;
using static IdentityService.AdminPanel.Tests.TestData;

namespace IdentityService.AdminPanel.Tests;

/// <summary>
/// قواعد کاربر و نقش: یک دامنه برای هر کاربر، نقش سیستمی، ماتریس فقط روی کاتالوگ (منوهای فعلی دست‌نخورده)،
/// دسترسی جدای کاربر، ضد ارتقای دسترسی، حفاظت آخرین ادمین.
/// </summary>
public class UserAndRoleRuleTests
{
    // ── کاربر و دامنه ───────────────────────────────────────────

    [Fact]
    public void R_U1_user_name_is_normalized_and_blank_email_is_null()
    {
        var user = PanelUserEntity.Create(1, "  Ali.Rezaei ", "hash", " علی رضایی ", " A1 ", "  ", Now);
        Assert.Equal("ali.rezaei", user.UserName);
        Assert.Equal("علی رضایی", user.FullName);
        Assert.Equal("A1", user.UserCode);
        Assert.Null(user.Email);
        Assert.True(user.IsActive);
    }

    [Fact]
    public void R_U2_all_roles_of_a_user_must_have_the_same_scope_type()
    {
        var user = User();
        var ex = Throws(() => user.ReplaceRoles([Role("g", AccessScopeType.Global), Role("b", AccessScopeType.Branch)], null),
            IdentityDomainErrors.MixedScopes);
        Assert.Contains("یک نوع دامنه", ex.Message);
        Assert.Empty(user.PanelUserRoles);
    }

    [Fact]
    public void R_U3_branch_role_needs_the_users_branch_and_the_branch_cannot_be_cleared()
    {
        Throws(() => User(branchCode: null).ReplaceRoles([Role("b", AccessScopeType.Branch)], null), IdentityDomainErrors.ScopeMissing);

        var user = UserWith(Role("b", AccessScopeType.Branch), branchCode: "150002");
        Throws(() => user.SetBranch(null, null), IdentityDomainErrors.ScopeMissing);

        user.SetBranch("150003", "شعبه ونک");   // تغییر شعبه یعنی تغییر دامنه
        Assert.Equal(AccessScope.ForBranch("150003"), user.DataScope());
    }

    [Fact]
    public void R_U4_company_role_stores_the_company_and_a_global_role_clears_it()
    {
        var user = User();
        Throws(() => user.ReplaceRoles([Role("hr", AccessScopeType.Company)], null), IdentityDomainErrors.ScopeMissing);

        user.ReplaceRoles([Role("hr", AccessScopeType.Company)], " 1 ");
        Assert.Equal("1", user.CompanyId);
        Assert.Equal(AccessScope.ForCompany("1"), user.DataScope());

        user.ReplaceRoles([Role("admin", AccessScopeType.Global)], "1");
        Assert.Null(user.CompanyId);
        Assert.Equal(AccessScope.Global, user.DataScope());
    }

    [Fact]
    public void R_U5_replacing_roles_reports_whether_anything_changed()
    {
        var role = Role("b", AccessScopeType.Branch);
        var user = User();
        Assert.True(user.ReplaceRoles([role], null));
        Assert.False(user.ReplaceRoles([role], null));
        Assert.True(user.ReplaceRoles([Role("b2", AccessScopeType.Branch)], null));
        Assert.Single(user.PanelUserRoles);
    }

    [Fact]
    public void R_U6_inactive_role_cannot_be_assigned()
    {
        var role = Role("b", AccessScopeType.Branch);
        role.IsActive = false;
        Throws(() => User().ReplaceRoles([role], null), IdentityDomainErrors.RoleInactive);
    }

    // ── نقش و ماتریس ─────────────────────────────────────────────

    [Fact]
    public void R_R1_system_roles_cannot_be_deactivated_or_change_scope()
    {
        var role = SystemRole("admin", AccessScopeType.Global);
        Throws(role.Deactivate, IdentityDomainErrors.SystemRoleProtected);
        Throws(() => role.ChangeAllowedScopeType(AccessScopeType.Branch), IdentityDomainErrors.SystemRoleProtected);
        role.ChangeAllowedScopeType(AccessScopeType.Global);   // همان دامنه، بدون خطا
    }

    [Fact]
    public void R_R2_scope_type_of_an_assigned_role_cannot_change()
    {
        var role = Role("b", AccessScopeType.Branch);
        UserWith(role);
        role.PanelUserRoles.Add(new PanelUserRoleEntity { RoleId = role.Id, Role = role });
        Throws(() => role.ChangeAllowedScopeType(AccessScopeType.Global), IdentityDomainErrors.InvalidScope);
    }

    [Fact]
    public void R_R3_saving_the_matrix_keeps_the_projects_current_menus_on_the_role()
    {
        // نقش ادمین فعلی پروژه با منوی «مدیریت مشتریان» (بدون کلید) + یک مجوز پنل
        var customers = LegacyMenu("مدیریت مشتریان", "/customers");
        var view = Menu("facility.companies.view", isInternal: false);
        var create = Menu("facility.companies.create");
        var role = Role("SuperAdmin", AccessScopeType.Global, customers, view);

        Assert.True(role.SetMenus([create]));

        var menuIds = role.RolePanelMenus.Select(rm => rm.PanelMenuId).ToList();
        Assert.Contains(customers.Id, menuIds);   // منوی فعلی پروژه دست نخورد
        Assert.Contains(create.Id, menuIds);
        Assert.DoesNotContain(view.Id, menuIds);
    }

    [Fact]
    public void R_R4_matrix_accepts_only_active_catalog_rows_and_reports_changes()
    {
        var view = Menu("facility.companies.view", isInternal: false);
        var role = Role("r", AccessScopeType.Global, view);

        Assert.False(role.SetMenus([view]));
        Throws(() => role.SetMenus([LegacyMenu("x", "/x")]), IdentityDomainErrors.NotAPermission);
        Throws(() => role.SetMenus([Menu("facility.audit.restore", active: false)]), IdentityDomainErrors.PermissionInactive);
        Assert.True(role.SetMenus([]));
        Assert.Empty(role.RolePanelMenus);
    }

    // ── دسترسی جدای کاربر ───────────────────────────────────────

    [Fact]
    public void R_O1_user_override_set_change_and_remove_report_changes()
    {
        var export = Menu("facility.dashboard.export");
        var user = User();

        Assert.True(user.SetMenuOverride(export, PermissionEffect.Allow, Actor, Now));
        Assert.False(user.SetMenuOverride(export, PermissionEffect.Allow, Actor, Now));
        Assert.True(user.SetMenuOverride(export, PermissionEffect.Deny, Actor, Now));
        Assert.Equal(PermissionEffect.Deny, Assert.Single(user.PanelUserMenus).Effect);
        Assert.True(user.RemoveMenuOverride(export.Id));
        Assert.False(user.RemoveMenuOverride(export.Id));
        Throws(() => user.SetMenuOverride(LegacyMenu("x", "/x"), PermissionEffect.Allow, Actor, Now), IdentityDomainErrors.NotAPermission);
    }

    // ── ضد ارتقا و آخرین ادمین ───────────────────────────────────

    [Fact]
    public void R_G1_branch_user_can_grant_only_what_they_have_in_their_own_branch()
    {
        var view = Menu("facility.companies.view", isInternal: false);
        var actor = EffectivePermissions.Build(UserWith(Role("b", AccessScopeType.Branch, view), branchCode: "150002"));

        Assert.Null(GrantGuard.FindUngrantable(actor, [view.PermissionKey!], AccessScope.ForBranch("150002")));
        Assert.Equal(view.PermissionKey, GrantGuard.FindUngrantable(actor, [view.PermissionKey!], AccessScope.ForBranch("150003")));
        Assert.Equal(view.PermissionKey, GrantGuard.FindUngrantable(actor, [view.PermissionKey!], AccessScope.Global));
        Assert.Equal("facility.companies.create", GrantGuard.FindUngrantable(actor, ["facility.companies.create"], AccessScope.ForBranch("150002")));
    }

    [Fact]
    public void R_G2_global_admin_can_grant_in_any_scope()
    {
        var view = Menu("facility.companies.view", isInternal: false);
        var admin = EffectivePermissions.Build(UserWith(Role("admin", AccessScopeType.Global, view)));
        Assert.Null(GrantGuard.FindUngrantable(admin, [view.PermissionKey!], AccessScope.ForBranch("150003")));
        Assert.Null(GrantGuard.FindUngrantable(admin, [view.PermissionKey!], AccessScope.ForCompany("9")));
    }

    [Fact]
    public void R_G3_target_stronger_than_the_actor_is_protected()
    {
        var read = Menu(AdminPermissionKeys.UsersRead, isInternal: false);
        var assign = Menu(AdminPermissionKeys.UsersAssign);
        var digital = EffectivePermissions.Build(UserWith(Role("digital", AccessScopeType.Global, read)));
        var admin = EffectivePermissions.Build(UserWith(Role("admin", AccessScopeType.Global, read, assign)));

        Assert.Contains(AdminPermissionKeys.UsersAssign, GrantGuard.FindUncoveredGrant(digital, admin));
        Assert.Null(GrantGuard.FindUncoveredGrant(admin, digital));
        Assert.Null(GrantGuard.FindUncoveredGrant(digital, EffectivePermissions.None));
    }

    [Fact]
    public void R_L1_only_an_active_user_with_global_assign_counts_as_admin()
    {
        var assign = Menu(AdminPermissionKeys.UsersAssign);
        var admin = UserWith(Role("admin", AccessScopeType.Global, assign));
        var branch = UserWith(Role("b", AccessScopeType.Branch, assign));

        Assert.True(LastAdminGuard.HoldsGlobally(admin));
        Assert.False(LastAdminGuard.HoldsGlobally(branch));   // فقط در شعبهٔ خودش
        admin.Deactivate();
        Assert.False(LastAdminGuard.HoldsGlobally(admin));
    }
}
