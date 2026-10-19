using static IdentityService.AdminPanel.Tests.TestData;

namespace IdentityService.AdminPanel.Tests;

/// <summary>
/// مجوز مؤثر: کلیدها از RolePanelMenu نقش‌ها ± دسترسی جدای کاربر، و یک دامنه برای کاربر
/// (سراسری، شعبهٔ خودش، یا شرکت خودش).
/// </summary>
public class ScopeAndPermissionTests
{
    [Fact]
    public void R_S1_global_covers_every_resource()
    {
        Assert.True(AccessScope.Global.Covers(Branch("150002")));
        Assert.True(AccessScope.Global.Covers(Company("1")));
        Assert.True(AccessScope.Global.Covers(ResourceScope.None));
    }

    [Fact]
    public void R_S2_branch_covers_only_resources_of_the_same_branch()
    {
        var scope = AccessScope.ForBranch("150002");
        Assert.True(scope.Covers(Branch("150002")));
        Assert.True(scope.Covers(Company("1", "150002")));
        Assert.False(scope.Covers(Branch("150003")));
        Assert.False(scope.Covers(ResourceScope.None));
    }

    [Fact]
    public void R_S3_company_covers_only_the_same_company_even_in_the_same_branch()
    {
        var scope = AccessScope.ForCompany("1");
        Assert.True(scope.Covers(Company("1", "150002")));
        Assert.False(scope.Covers(Company("2", "150002")));
        Assert.False(scope.Covers(Branch("150002")));
    }

    [Fact]
    public void R_S4_invalid_scopes_are_rejected()
    {
        Throws(() => AccessScope.ForBranch(" "), IdentityDomainErrors.InvalidScope);
        Throws(() => AccessScope.From(AccessScopeType.Global, "x"), IdentityDomainErrors.InvalidScope);
        Throws(() => AccessScope.From((AccessScopeType)9, null), IdentityDomainErrors.InvalidScope);
    }

    [Fact]
    public void R_P1_branch_role_applies_only_in_the_users_own_branch()
    {
        var approve = Menu("facility.credit-approval.approve");
        var user = UserWith(Role("branch_user", AccessScopeType.Branch, approve), branchCode: "150002");

        var p = EffectivePermissions.Build(user);

        Assert.Equal(AccessScope.ForBranch("150002"), p.Scope);
        Assert.True(p.Can(approve.PermissionKey!, Company("1", "150002")));
        Assert.False(p.Can(approve.PermissionKey!, Company("3", "150003")));
        Assert.True(p.HasAnywhere(approve.PermissionKey!));
        Assert.False(p.Can("facility.companies.delete", Company("1", "150002")));   // کلیدی که نقش ندارد
        Assert.Equal(new[] { AccessScope.ForBranch("150002") }, p.ScopesFor(approve.PermissionKey!).ToArray());
    }

    [Fact]
    public void R_P2_company_role_uses_the_users_company()
    {
        var view = Menu("facility.personnel.view", isInternal: false);
        var user = UserWith(Role("company_hr", AccessScopeType.Company, view), companyId: "1");

        var p = EffectivePermissions.Build(user);

        Assert.Equal("1", user.CompanyId);
        Assert.True(p.Can(view.PermissionKey!, Company("1", "150002")));
        Assert.False(p.Can(view.PermissionKey!, Company("2", "150002")));
    }

    [Fact]
    public void R_P3_user_deny_removes_a_key_the_role_gives()
    {
        var view = Menu("facility.companies.view", isInternal: false);
        var create = Menu("facility.companies.create");
        var user = UserWith(Role("branch_user", AccessScopeType.Branch, view, create));
        user.SetMenuOverride(create, PermissionEffect.Deny, Actor, Now);

        var p = EffectivePermissions.Build(user);

        Assert.True(p.HasAnywhere(view.PermissionKey!));
        Assert.False(p.HasAnywhere(create.PermissionKey!));
        Assert.DoesNotContain(p.Grants, g => g.Key == create.PermissionKey);
    }

    [Fact]
    public void R_P4_user_allow_adds_a_key_only_inside_the_users_scope()
    {
        var view = Menu("facility.companies.view", isInternal: false);
        var export = Menu("facility.dashboard.export");
        var user = UserWith(Role("branch_user", AccessScopeType.Branch, view), branchCode: "150002");
        user.SetMenuOverride(export, PermissionEffect.Allow, Actor, Now);

        var p = EffectivePermissions.Build(user);

        Assert.True(p.Can(export.PermissionKey!, Branch("150002")));
        Assert.False(p.Can(export.PermissionKey!, Branch("150003")));
    }

    [Fact]
    public void R_P5_inactive_user_role_menu_and_menus_without_key_give_nothing()
    {
        var view = Menu("facility.companies.view", isInternal: false);
        var off = Menu("facility.companies.create", active: false);
        var legacy = LegacyMenu("مدیریت مشتریان", "/customers");
        var role = Role("branch_user", AccessScopeType.Branch, view, off, legacy);
        var user = UserWith(role);

        var p = EffectivePermissions.Build(user);
        Assert.True(p.HasAnywhere(view.PermissionKey!));
        Assert.False(p.HasAnywhere(off.PermissionKey!));      // ردیف غیرفعال
        Assert.Single(p.Keys);                                  // منوی بدون کلید مجوز نیست

        role.IsActive = false;
        Assert.False(EffectivePermissions.Build(user).HasAnywhere(view.PermissionKey!));   // نقش غیرفعال

        role.IsActive = true;
        user.Deactivate();
        Assert.False(EffectivePermissions.Build(user).HasAnywhere(view.PermissionKey!));   // کاربر غیرفعال
    }

    [Fact]
    public void R_P6_keys_are_case_insensitive()
    {
        var view = Menu("facility.companies.view", isInternal: false);
        var p = EffectivePermissions.Build(UserWith(Role("r", AccessScopeType.Global, view)));
        Assert.True(p.HasAnywhere("Facility.Companies.View"));
    }

    [Fact]
    public void R_P7_snapshot_in_cache_rebuilds_the_same_permissions()
    {
        var view = Menu("facility.companies.view", isInternal: false);
        var original = EffectivePermissions.Build(UserWith(Role("r", AccessScopeType.Branch, view), branchCode: "150002"));

        var copy = EffectivePermissions.FromSnapshot(original.ToSnapshot());

        Assert.Equal(original.Scope, copy.Scope);
        foreach (var resource in new[] { Branch("150002"), Branch("150003"), ResourceScope.None })
            Assert.Equal(original.Can(view.PermissionKey!, resource), copy.Can(view.PermissionKey!, resource));
        Assert.Null(EffectivePermissions.FromSnapshot(EffectivePermissions.None.ToSnapshot()).Scope);
    }

    [Fact]
    public void R_P8_user_without_an_active_role_has_no_permissions_even_with_allows()
    {
        var export = Menu("facility.dashboard.export");
        var user = User();
        user.SetMenuOverride(export, PermissionEffect.Allow, Actor, Now);

        var p = EffectivePermissions.Build(user);

        Assert.Null(p.Scope);
        Assert.False(p.HasAnywhere(export.PermissionKey!));
        Assert.Empty(p.Grants);
    }

    [Fact]
    public void R_P9_corrupt_data_with_two_scope_types_gives_nothing()
    {
        var view = Menu("facility.companies.view", isInternal: false);
        var user = UserWith(Role("global", AccessScopeType.Global, view));
        // دادهٔ خراب (مثلاً دستی در دیتابیس): نقش دوم با دامنهٔ دیگر
        var branchRole = Role("branch", AccessScopeType.Branch, view);
        user.PanelUserRoles.Add(new PanelUserRoleEntity { RoleId = branchRole.Id, Role = branchRole, PanelUser = user });

        Assert.Same(EffectivePermissions.None, EffectivePermissions.Build(user));
    }

    [Fact]
    public void R_P10_grants_for_facility_carry_the_users_scope()
    {
        var view = Menu("facility.companies.view", isInternal: false);
        var p = EffectivePermissions.Build(UserWith(Role("hr", AccessScopeType.Company, view), companyId: "7"));

        var grant = Assert.Single(p.Grants);
        Assert.Equal(("facility.companies.view", AccessScopeType.Company, "7", PermissionEffect.Allow),
            (grant.Key, grant.ScopeType, grant.ScopeId, grant.Effect));
    }
}
