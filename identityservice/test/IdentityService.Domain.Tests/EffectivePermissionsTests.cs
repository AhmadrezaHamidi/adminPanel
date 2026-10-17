using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using static IdentityService.Domain.Tests.TestData;

namespace IdentityService.Domain.Tests;

public class EffectivePermissionsTests
{
    private const string Key = "facility.requests.approve";

    [Fact]
    public void Role_permission_applies_only_within_assignment_scope()
    {
        var p = Permission(Key);
        var user = User();
        user.AssignRole(Role(AccessScopeType.Branch, p), AccessScope.ForBranch("B1"), 1, Now);

        var eff = EffectivePermissions.Build(user);

        Assert.True(eff.Can(Key, new ResourceScope("B1", null)));
        Assert.False(eff.Can(Key, new ResourceScope("B2", null)));
        Assert.False(eff.Can(Key, ResourceScope.None));
        Assert.True(eff.HasAnywhere(Key));
    }

    [Fact]
    public void Scope_comes_from_the_same_assignment_not_the_widest_one()
    {
        // نقش A (مجوز تأیید) در شعبهٔ B1، نقش B (فقط مشاهده) سراسری → تأیید در B2 نباید مجاز باشد.
        var approve = Permission(Key);
        var view = Permission("facility.requests.read");
        var user = User();
        user.AssignRole(Role(AccessScopeType.Branch, approve), AccessScope.ForBranch("B1"), 1, Now);
        user.AssignRole(Role(AccessScopeType.Global, view), AccessScope.Global, 1, Now);

        var eff = EffectivePermissions.Build(user);

        Assert.False(eff.Can(Key, new ResourceScope("B2", null)));
        Assert.True(eff.Can("facility.requests.read", new ResourceScope("B2", null)));
    }

    [Fact]
    public void Deny_override_beats_role_allow_in_covered_scope()
    {
        var p = Permission(Key);
        var user = User();
        user.AssignRole(Role(AccessScopeType.Global, p), AccessScope.Global, 1, Now);
        user.SetPermissionOverride(p, PermissionEffect.Deny, AccessScope.ForBranch("B1"), 1, Now);

        var eff = EffectivePermissions.Build(user);

        Assert.False(eff.Can(Key, new ResourceScope("B1", null)));
        Assert.True(eff.Can(Key, new ResourceScope("B2", null)));
        Assert.True(eff.HasAnywhere(Key));
    }

    [Fact]
    public void Global_deny_removes_permission_everywhere()
    {
        var p = Permission(Key);
        var user = User();
        user.AssignRole(Role(AccessScopeType.Global, p), AccessScope.Global, 1, Now);
        user.SetPermissionOverride(p, PermissionEffect.Deny, AccessScope.Global, 1, Now);

        var eff = EffectivePermissions.Build(user);

        Assert.False(eff.HasAnywhere(Key));
        Assert.False(eff.Can(Key, new ResourceScope("B1", "C1")));
    }

    [Fact]
    public void Allow_override_grants_without_role()
    {
        var p = Permission(Key);
        var user = User();
        user.SetPermissionOverride(p, PermissionEffect.Allow, AccessScope.ForCompany("C1"), 1, Now);

        var eff = EffectivePermissions.Build(user);

        Assert.True(eff.Can(Key, new ResourceScope(null, "C1")));
        Assert.False(eff.Can(Key, new ResourceScope(null, "C2")));
    }

    [Fact]
    public void Inactive_user_role_or_permission_grants_nothing()
    {
        var p = Permission(Key);
        var inactiveP = Permission("x.inactive");
        var role = Role(AccessScopeType.Global, p, inactiveP);
        var user = User();
        user.AssignRole(role, AccessScope.Global, 1, Now);

        inactiveP.Deactivate();
        Assert.False(EffectivePermissions.Build(user).HasAnywhere("x.inactive"));

        role.IsActive = false;
        Assert.False(EffectivePermissions.Build(user).HasAnywhere(Key));

        role.IsActive = true;
        user.Deactivate(1, Now);
        Assert.False(EffectivePermissions.Build(user).HasAnywhere(Key));
    }

    [Fact]
    public void Keys_are_case_insensitive()
    {
        var p = Permission(Key);
        var user = User();
        user.AssignRole(Role(AccessScopeType.Global, p), AccessScope.Global, 1, Now);

        Assert.True(EffectivePermissions.Build(user).Can(Key.ToUpperInvariant(), ResourceScope.None));
    }

    [Fact]
    public void Snapshot_round_trip_keeps_allows_denies_and_version()
    {
        var p = Permission(Key);
        var user = User();
        user.AssignRole(Role(AccessScopeType.Global, p), AccessScope.Global, 1, Now);
        user.SetPermissionOverride(p, PermissionEffect.Deny, AccessScope.ForBranch("B1"), 1, Now);
        var original = EffectivePermissions.Build(user);

        var restored = EffectivePermissions.FromSnapshot(original.ToSnapshot());

        Assert.Equal(original.PermissionVersion, restored.PermissionVersion);
        Assert.False(restored.Can(Key, new ResourceScope("B1", null)));
        Assert.True(restored.Can(Key, new ResourceScope("B2", null)));
    }

    [Fact]
    public void ScopesFor_returns_allowed_scopes_for_query_filtering()
    {
        var p = Permission(Key);
        var user = User();
        user.AssignRole(Role(AccessScopeType.Branch, p), AccessScope.ForBranch("B1"), 1, Now);
        user.AssignRole(Role(AccessScopeType.Branch, p), AccessScope.ForBranch("B2"), 1, Now);

        var scopes = EffectivePermissions.Build(user).ScopesFor(Key);

        Assert.Equal(2, scopes.Count);
        Assert.Empty(EffectivePermissions.Build(user).ScopesFor("none"));
    }

    [Fact]
    public void ForClient_applies_denies_so_the_frontend_hides_refused_actions()
    {
        var approve = Permission(Key);
        var view = Permission("facility.requests.read");
        var export = Permission("facility.requests.export");
        var user = User();
        user.AssignRole(Role(AccessScopeType.Branch, approve, view, export), AccessScope.ForBranch("B1"), 1, Now);
        user.AssignRole(Role(AccessScopeType.Branch, approve), AccessScope.ForBranch("B2"), 1, Now);
        user.SetPermissionOverride(approve, PermissionEffect.Deny, AccessScope.ForBranch("B1"), 1, Now);   // هم‌دامنه
        user.SetPermissionOverride(view, PermissionEffect.Deny, AccessScope.Global, 1, Now);               // سراسری

        var client = EffectivePermissions.Build(user).ForClient();

        Assert.Equal([AccessScope.ForBranch("B2")], client[Key]);       // فقط B1 حذف شد
        Assert.False(client.ContainsKey("facility.requests.read"));     // Deny سراسری کل کلید را برمی‌دارد
        Assert.Equal([AccessScope.ForBranch("B1")], client["facility.requests.export"]);
    }

    [Fact]
    public void ForClient_keeps_global_allow_when_only_one_branch_is_denied()
    {
        var p = Permission(Key);
        var user = User();
        user.AssignRole(Role(AccessScopeType.Global, p), AccessScope.Global, 1, Now);
        user.SetPermissionOverride(p, PermissionEffect.Deny, AccessScope.ForBranch("B1"), 1, Now);

        // سرور فقط B1 را رد می‌کند (Can)؛ برای بقیهٔ شعب دکمه لازم است
        Assert.Equal([AccessScope.Global], EffectivePermissions.Build(user).ForClient()[Key]);
    }
}
