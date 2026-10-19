using static IdentityService.AdminPanel.Tests.TestData;

namespace IdentityService.AdminPanel.Tests;

/// <summary>قاعدهٔ دامنه و مجوز مؤثر: هر نقش فقط در دامنهٔ انتساب خودش اثر دارد؛ Deny بر Allow مقدم است.</summary>
public class ScopeAndPermissionTests
{
    // ── AccessScope ──

    [Fact]
    public void R_S1_global_covers_every_resource()
    {
        Assert.True(AccessScope.Global.Covers(ResourceScope.None));
        Assert.True(AccessScope.Global.Covers(Branch("150002")));
        Assert.True(AccessScope.Global.Covers(Company("1", "150002")));
    }

    [Fact]
    public void R_S2_branch_covers_only_resources_of_the_same_branch()
    {
        var scope = AccessScope.ForBranch("150002");
        Assert.True(scope.Covers(Branch("150002")));
        Assert.True(scope.Covers(Company("1", "150002")));     // شرکتِ همان شعبه
        Assert.False(scope.Covers(Branch("150003")));
        Assert.False(scope.Covers(Company("1")));               // شرکت بدون کد شعبه
        Assert.False(scope.Covers(ResourceScope.None));         // منبع بی‌دامنه (مثل نقش‌ها) فقط با سراسری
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
        Throws(() => AccessScope.ForCompany(""), IdentityDomainErrors.InvalidScope);
        Throws(() => AccessScope.From(AccessScopeType.Global, "1"), IdentityDomainErrors.InvalidScope);
        Assert.Equal(AccessScope.ForBranch("150002"), AccessScope.From(AccessScopeType.Branch, " 150002 "));
    }

    // ── EffectivePermissions ──

    [Fact]
    public void R_P1_role_permission_applies_only_in_the_assignment_scope()
    {
        var approve = Permission("facility.credit-approval.approve");
        var user = UserWith(Role("branch_user", AccessScopeType.Branch, approve), AccessScope.ForBranch("150002"));
        var p = EffectivePermissions.Build(user);

        Assert.True(p.Can(approve.Key, Company("1", "150002")));
        Assert.False(p.Can(approve.Key, Company("3", "150003")));
        Assert.True(p.HasAnywhere(approve.Key));
        Assert.False(p.Can("facility.companies.delete", Company("1", "150002")));   // کلیدی که نقش ندارد
        Assert.Equal(new[] { AccessScope.ForBranch("150002") }, p.ScopesFor(approve.Key).ToArray());
    }

    [Fact]
    public void R_P2_same_role_in_two_branches_gives_both_branches()
    {
        var view = Permission("facility.companies.view");
        var role = Role("branch_user", AccessScopeType.Branch, view);
        var user = UserWith(role, AccessScope.ForBranch("150002"));
        user.AssignRole(role, AccessScope.ForBranch("150003"), Actor, Now);
        var p = EffectivePermissions.Build(user);

        Assert.True(p.Can(view.Key, Branch("150002")));
        Assert.True(p.Can(view.Key, Branch("150003")));
        Assert.False(p.Can(view.Key, Branch("150004")));
    }

    [Fact]
    public void R_P3_deny_beats_allow_only_in_its_own_scope()
    {
        var view = Permission("facility.companies.view");
        var role = Role("branch_user", AccessScopeType.Branch, view);
        var user = UserWith(role, AccessScope.ForBranch("150002"));
        user.AssignRole(role, AccessScope.ForBranch("150003"), Actor, Now);
        user.SetPermissionOverride(view, PermissionEffect.Deny, AccessScope.ForBranch("150003"), Actor, Now);
        var p = EffectivePermissions.Build(user);

        Assert.True(p.Can(view.Key, Branch("150002")));
        Assert.False(p.Can(view.Key, Branch("150003")));
        Assert.True(p.HasAnywhere(view.Key));
    }

    [Fact]
    public void R_P4_global_deny_removes_the_key_everywhere()
    {
        var view = Permission("facility.companies.view");
        var user = UserWith(Role("admin", AccessScopeType.Global, view), AccessScope.Global);
        user.SetPermissionOverride(view, PermissionEffect.Deny, AccessScope.Global, Actor, Now);
        var p = EffectivePermissions.Build(user);

        Assert.False(p.HasAnywhere(view.Key));
        Assert.False(p.Can(view.Key, Branch("150002")));
    }

    [Fact]
    public void R_P5_direct_allow_adds_a_key_the_roles_do_not_have()
    {
        var export = Permission("facility.dashboard.export");
        var user = User();
        user.SetPermissionOverride(export, PermissionEffect.Allow, AccessScope.ForCompany("1"), Actor, Now);
        var p = EffectivePermissions.Build(user);

        Assert.True(p.Can(export.Key, Company("1")));
        Assert.False(p.Can(export.Key, Company("2")));
    }

    [Fact]
    public void R_P6_inactive_user_role_or_permission_gives_nothing()
    {
        var view = Permission("facility.companies.view");
        var off = Permission("facility.companies.create", active: true);
        var role = Role("branch_user", AccessScopeType.Branch, view, off);
        var user = UserWith(role, AccessScope.ForBranch("150002"));

        off.IsActive = false;
        Assert.False(EffectivePermissions.Build(user).Can(off.Key, Branch("150002")));   // مجوز غیرفعال
        Assert.True(EffectivePermissions.Build(user).Can(view.Key, Branch("150002")));

        role.IsActive = false;
        Assert.False(EffectivePermissions.Build(user).HasAnywhere(view.Key));            // نقش غیرفعال

        role.IsActive = true;
        user.Deactivate(Actor, Now);
        Assert.False(EffectivePermissions.Build(user).HasAnywhere(view.Key));            // کاربر غیرفعال
    }

    [Fact]
    public void R_P7_keys_are_case_insensitive()
    {
        var view = Permission("facility.companies.view");
        var p = EffectivePermissions.Build(UserWith(Role("admin", AccessScopeType.Global, view), AccessScope.Global));
        Assert.True(p.HasAnywhere("Facility.Companies.View"));
    }

    [Fact]
    public void R_P8_snapshot_in_cache_rebuilds_the_same_permissions_and_version()
    {
        var view = Permission("facility.companies.view");
        var role = Role("branch_user", AccessScopeType.Branch, view);
        var user = UserWith(role, AccessScope.ForBranch("150002"));
        user.SetPermissionOverride(view, PermissionEffect.Deny, AccessScope.ForBranch("150003"), Actor, Now);
        var original = EffectivePermissions.Build(user);

        var copy = EffectivePermissions.FromSnapshot(original.ToSnapshot());

        Assert.Equal(original.PermissionVersion, copy.PermissionVersion);
        foreach (var resource in new[] { Branch("150002"), Branch("150003"), Branch("150004"), ResourceScope.None })
            Assert.Equal(original.Can(view.Key, resource), copy.Can(view.Key, resource));
    }
}
