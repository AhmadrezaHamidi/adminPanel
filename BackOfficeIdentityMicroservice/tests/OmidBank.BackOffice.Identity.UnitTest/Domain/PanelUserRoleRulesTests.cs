using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

/// <summary>
/// Domain fix 2: <see cref="PanelUser.ChangeProfile"/> keeps the role scope rule.
/// Domain fix 3: <see cref="PanelUser.Join"/> refuses an inactive role or group.
/// </summary>
public class PanelUserRoleRulesTests
{
    private static PanelUserDetails Profile(string? branchCode, string? branchName = null) =>
        new("مهسا کریمی", null, null, branchCode, branchName ?? (branchCode is null ? null : "شعبه مرکزی"));

    // ── Domain fix 2: ChangeProfile ──────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void a_branch_role_user_cannot_lose_the_branch_code(string? emptyBranch)
    {
        var user = Make.User(branchCode: "101");
        var branchRole = Make.RoleOf(ERoleScope.Branch);
        user.AssignRoles([branchRole], null, Make.Now);

        var act = () => user.ChangeProfile(Profile(emptyBranch), [branchRole], Make.Now.AddMinutes(1));

        act.Should().Throw<BranchRequiredForRoleException>();
    }

    [Fact]
    public void a_refused_profile_leaves_the_user_as_it_was()
    {
        var user = Make.User(branchCode: "101");
        var branchRole = Make.RoleOf(ERoleScope.Branch);
        user.AssignRoles([branchRole], null, Make.Now);

        var act = () => user.ChangeProfile(new PanelUserDetails("نام تازه", null, null, null, null), [branchRole],
            Make.Now.AddMinutes(1));

        act.Should().Throw<BranchRequiredForRoleException>();
        user.BranchCode!.Value.Should().Be("101");
        user.FullName.Should().Be("مهسا کریمی");
        user.ModifiedAt.Should().Be(Make.Now);
    }

    [Fact]
    public void a_branch_role_user_can_move_to_another_branch()
    {
        var user = Make.User(branchCode: "101");
        var branchRole = Make.RoleOf(ERoleScope.Branch);
        user.AssignRoles([branchRole], null, Make.Now);

        user.ChangeProfile(Profile("202", "شعبه ونک"), [branchRole], Make.Now.AddMinutes(1));

        user.BranchCode!.Value.Should().Be("202");
        user.ResolveScope([branchRole]).Should().Be(new AccessScope(ERoleScope.Branch, "202"));
    }

    [Fact]
    public void a_global_role_user_may_clear_the_branch_code()
    {
        var user = Make.User(branchCode: "101");
        var globalRole = Make.RoleOf(ERoleScope.Global);
        user.AssignRoles([globalRole], null, Make.Now);

        user.ChangeProfile(Profile(null), [globalRole], Make.Now.AddMinutes(1));

        user.BranchCode.Should().BeNull();
        user.ModifiedAt.Should().Be(Make.Now.AddMinutes(1));
    }

    [Fact]
    public void a_global_role_next_to_a_branch_role_lets_the_branch_code_go()
    {
        var user = Make.User(branchCode: "101");
        var globalRole = Make.RoleOf(ERoleScope.Global);
        var branchRole = Make.RoleOf(ERoleScope.Branch);
        user.AssignRoles([globalRole, branchRole], null, Make.Now);

        user.ChangeProfile(Profile(null), [globalRole, branchRole], Make.Now.AddMinutes(1));

        user.BranchCode.Should().BeNull();
    }

    [Fact]
    public void roles_the_user_is_not_a_member_of_are_ignored()
    {
        var user = Make.User(branchCode: "101");
        var globalRole = Make.RoleOf(ERoleScope.Global);
        user.AssignRoles([globalRole], null, Make.Now);
        var someoneElsesBranchRole = Make.RoleOf(ERoleScope.Branch);

        user.ChangeProfile(Profile(null), [globalRole, someoneElsesBranchRole], Make.Now.AddMinutes(1));

        user.BranchCode.Should().BeNull();
    }

    [Fact]
    public void a_branch_scoped_group_does_not_need_a_branch_code()
    {
        var user = Make.User(branchCode: "101");
        var globalRole = Make.RoleOf(ERoleScope.Global);
        var branchGroup = Make.RoleOf(ERoleScope.Branch, ERoleKind.Group);
        user.AssignRoles([globalRole], null, Make.Now);
        user.Join(branchGroup, [globalRole], Make.Now);

        user.ChangeProfile(Profile(null), [globalRole, branchGroup], Make.Now.AddMinutes(1));

        user.BranchCode.Should().BeNull();
    }

    [Fact]
    public void a_company_role_user_can_change_the_profile_and_keeps_the_company()
    {
        var user = Make.User();
        var companyRole = Make.RoleOf(ERoleScope.Company);
        user.AssignRoles([companyRole], "C-7", Make.Now);

        user.ChangeProfile(Profile(null), [companyRole], Make.Now.AddMinutes(1));

        user.CompanyId!.Value.Should().Be("C-7");
        user.ResolveScope([companyRole]).Should().Be(new AccessScope(ERoleScope.Company, "C-7"));
    }

    [Fact]
    public void an_inactive_branch_role_does_not_need_a_branch_code()
    {
        var user = Make.User(branchCode: "101");
        var branchRole = Make.RoleOf(ERoleScope.Branch);
        user.AssignRoles([branchRole], null, Make.Now);
        branchRole.Deactivate(Make.Now);

        user.ChangeProfile(Profile(null), [branchRole], Make.Now.AddMinutes(1));

        user.BranchCode.Should().BeNull();
    }

    [Fact]
    public void a_user_without_roles_can_change_the_profile()
    {
        var user = Make.User(branchCode: "101");

        user.ChangeProfile(Profile(null), [], Make.Now.AddMinutes(1));

        user.BranchCode.Should().BeNull();
    }

    [Fact]
    public void a_too_long_branch_code_is_refused_before_the_scope_check()
    {
        var user = Make.User(branchCode: "101");
        var branchRole = Make.RoleOf(ERoleScope.Branch);
        user.AssignRoles([branchRole], null, Make.Now);

        var act = () => user.ChangeProfile(Profile(new string('1', PanelUser.BranchCodeMaxLength + 1)), [branchRole],
            Make.Now.AddMinutes(1));

        act.Should().Throw<BranchCodeTooLongException>();
        user.BranchCode!.Value.Should().Be("101");
    }

    [Fact]
    public void the_current_roles_are_required()
    {
        var user = Make.User();

        var act = () => user.ChangeProfile(Profile(null), null!, Make.Now);

        act.Should().Throw<ArgumentNullException>();
    }

    // ── Domain fix 3: Join ───────────────────────────────────────────────────

    [Theory]
    [InlineData(ERoleKind.Role)]
    [InlineData(ERoleKind.Group)]
    public void nobody_joins_an_inactive_role_or_group(ERoleKind kind)
    {
        var user = Make.User();
        var inactive = Make.RoleOf(ERoleScope.Global, kind, active: false);

        var act = () => user.Join(inactive, [], Make.Now.AddMinutes(1));

        act.Should().Throw<RoleInactiveException>();
        user.IsMemberOf(inactive.BusinessId).Should().BeFalse();
        user.ModifiedAt.Should().Be(Make.Now);
    }

    [Fact]
    public void a_role_switched_off_after_joining_does_not_fail_a_second_join()
    {
        var user = Make.User();
        var role = Make.RoleOf(ERoleScope.Global);
        user.Join(role, [], Make.Now);
        role.Deactivate(Make.Now.AddMinutes(1));

        var act = () => user.Join(role, [role], Make.Now.AddMinutes(2));

        act.Should().NotThrow();
        user.IsMemberOf(role.BusinessId).Should().BeTrue();
        user.Roles.Should().HaveCount(1);
    }

    [Fact]
    public void a_role_switched_on_again_can_be_joined()
    {
        var user = Make.User();
        var role = Make.RoleOf(ERoleScope.Global, active: false);
        role.Activate(Make.Now);

        user.Join(role, [], Make.Now.AddMinutes(1));

        user.IsMemberOf(role.BusinessId).Should().BeTrue();
    }

    [Fact]
    public void an_inactive_role_is_refused_before_the_scope_check()
    {
        var user = Make.User();
        var inactiveBranchRole = Make.RoleOf(ERoleScope.Branch, active: false);

        var act = () => user.Join(inactiveBranchRole, [], Make.Now);

        act.Should().Throw<RoleInactiveException>("an inactive role is the first reason to refuse, not the missing branch");
    }
}
