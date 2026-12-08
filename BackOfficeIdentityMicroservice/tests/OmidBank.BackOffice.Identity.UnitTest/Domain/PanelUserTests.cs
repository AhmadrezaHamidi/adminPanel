using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

public class PanelUserTests
{
    [Fact]
    public void a_new_user_must_change_the_temporary_password()
    {
        var user = Make.User();

        user.MustChangePassword.Should().BeTrue();
        user.IsActive.Should().BeTrue();
        user.VerifyPassword(Make.TemporaryPassword, Make.Hasher).Should().BeTrue();
    }

    [Fact]
    public void replacing_the_temporary_password_clears_the_flag()
    {
        var user = Make.User();

        user.ReplaceTemporaryPassword(PlainPassword.Of("NewPass123"), Make.Hasher, Make.Now);

        user.MustChangePassword.Should().BeFalse();
        user.VerifyPassword("NewPass123", Make.Hasher).Should().BeTrue();
    }

    [Fact]
    public void the_temporary_password_cannot_be_kept()
    {
        var user = Make.User();

        var act = () => user.ReplaceTemporaryPassword(PlainPassword.Of(Make.TemporaryPassword), Make.Hasher, Make.Now);

        act.Should().Throw<PasswordReusedException>();
    }

    [Fact]
    public void change_password_needs_the_current_one()
    {
        var user = Make.User();

        var act = () => user.ChangePassword("wrong-123", PlainPassword.Of("NewPass123"), Make.Hasher, Make.Now);

        act.Should().Throw<PasswordCurrentWrongException>();
    }

    [Theory]
    [InlineData("short1")]
    [InlineData("onlyletters")]
    [InlineData("1234567890")]
    public void a_weak_password_is_refused(string password)
    {
        var act = () => PlainPassword.Of(password);

        act.Should().Throw<PasswordWeakException>();
    }

    [Fact]
    public void an_admin_reset_asks_for_a_new_password_again()
    {
        var user = Make.User();
        user.ReplaceTemporaryPassword(PlainPassword.Of("NewPass123"), Make.Hasher, Make.Now);

        user.ResetPassword(PlainPassword.Of("Reset1234"), Make.Hasher, Make.Now);

        user.MustChangePassword.Should().BeTrue();
    }

    [Fact]
    public void a_deactivated_user_cannot_log_in()
    {
        var user = Make.User();
        user.Deactivate(Make.Now);

        var act = user.EnsureCanLogIn;

        act.Should().Throw<PanelUserInactiveException>();
    }

    [Fact]
    public void a_global_role_gives_a_global_scope()
    {
        var user = Make.User();
        var role = Make.RoleOf(ERoleScope.Global);

        user.AssignRoles([role], null, Make.Now);

        user.IsMemberOf(role.BusinessId).Should().BeTrue();
        user.ResolveScope([role]).Should().Be(AccessScope.Global);
    }

    [Fact]
    public void roles_of_different_scopes_cannot_be_mixed()
    {
        var user = Make.User(branchCode: "101");

        var act = () => user.AssignRoles([Make.RoleOf(ERoleScope.Branch), Make.RoleOf(ERoleScope.Company)], "C-1", Make.Now);

        act.Should().Throw<RoleScopesMixedException>();
    }

    [Fact]
    public void a_branch_role_needs_a_branch()
    {
        var user = Make.User();

        var act = () => user.AssignRoles([Make.RoleOf(ERoleScope.Branch)], null, Make.Now);

        act.Should().Throw<BranchRequiredForRoleException>();
    }

    [Fact]
    public void a_company_role_needs_a_company_and_scopes_to_it()
    {
        var user = Make.User();
        var role = Make.RoleOf(ERoleScope.Company);

        var withoutCompany = () => user.AssignRoles([role], null, Make.Now);
        withoutCompany.Should().Throw<CompanyRequiredForRoleException>();

        user.AssignRoles([role], "C-7", Make.Now);
        user.ResolveScope([role]).Should().Be(new AccessScope(ERoleScope.Company, "C-7"));
    }

    [Fact]
    public void a_group_is_not_assigned_as_a_role()
    {
        var user = Make.User();

        var act = () => user.AssignRoles([Make.RoleOf(ERoleScope.Global, ERoleKind.Group)], null, Make.Now);

        act.Should().Throw<RoleKindMismatchException>();
    }

    [Fact]
    public void an_inactive_role_is_refused()
    {
        var user = Make.User();

        var act = () => user.AssignRoles([Make.RoleOf(ERoleScope.Global, active: false)], null, Make.Now);

        act.Should().Throw<RoleInactiveException>();
    }

    [Fact]
    public void assigning_roles_keeps_the_groups()
    {
        var user = Make.User();
        var group = Make.RoleOf(ERoleScope.Global, ERoleKind.Group);
        user.Join(group, [], Make.Now);

        user.AssignRoles([Make.RoleOf(ERoleScope.Global)], null, Make.Now);

        user.IsMemberOf(group.BusinessId).Should().BeTrue();
        user.Roles.Should().HaveCount(2);
    }
}
