using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

/// <summary>Domain fix 7: BranchCode and CompanyId are value objects, trimmed and checked in one place.</summary>
public class BranchCodeAndCompanyIdTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void an_empty_branch_code_is_no_branch_code(string? input) =>
        BranchCode.OfOptional(input).Should().BeNull();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void an_empty_company_id_is_no_company_id(string? input) =>
        CompanyId.OfOptional(input).Should().BeNull();

    [Fact]
    public void codes_are_trimmed()
    {
        BranchCode.OfOptional("  101 ")!.Value.Should().Be("101");
        CompanyId.OfOptional(" C-7  ")!.Value.Should().Be("C-7");
    }

    [Fact]
    public void the_longest_allowed_code_is_kept()
    {
        BranchCode.OfOptional(new string('1', BranchCode.MaxLength))!.Value.Should().HaveLength(BranchCode.MaxLength);
        CompanyId.OfOptional(new string('c', CompanyId.MaxLength))!.Value.Should().HaveLength(CompanyId.MaxLength);
    }

    [Fact]
    public void a_too_long_branch_code_is_refused()
    {
        var act = () => BranchCode.OfOptional(new string('1', BranchCode.MaxLength + 1));

        act.Should().Throw<BranchCodeTooLongException>();
    }

    [Fact]
    public void a_too_long_company_id_is_refused()
    {
        var act = () => CompanyId.OfOptional(new string('c', CompanyId.MaxLength + 1));

        act.Should().Throw<CompanyIdTooLongException>();
    }

    [Fact]
    public void the_length_is_checked_after_trimming()
    {
        var padded = "  " + new string('1', BranchCode.MaxLength) + "  ";

        BranchCode.OfOptional(padded)!.Value.Should().HaveLength(BranchCode.MaxLength);
    }

    [Fact]
    public void equal_codes_are_equal_values()
    {
        BranchCode.OfOptional("101").Should().Be(BranchCode.OfOptional(" 101 "));
        CompanyId.OfOptional("C-7").Should().NotBe(CompanyId.OfOptional("C-8"));
    }

    [Fact]
    public void reconstitute_keeps_the_stored_value()
    {
        BranchCode.Reconstitute("101").Value.Should().Be("101");
        CompanyId.Reconstitute("C-7").ToString().Should().Be("C-7");
    }

    // ── on PanelUser ─────────────────────────────────────────────────────────

    [Fact]
    public void the_user_keeps_a_trimmed_branch_code_and_scopes_to_it()
    {
        var user = Make.User(branchCode: "  101  ");
        var branchRole = Make.RoleOf(ERoleScope.Branch);
        user.AssignRoles([branchRole], null, Make.Now);

        user.BranchCode!.Value.Should().Be("101");
        user.ResolveScope([branchRole]).Should().Be(new AccessScope(ERoleScope.Branch, "101"));
    }

    [Fact]
    public void the_user_keeps_a_trimmed_company_id_and_scopes_to_it()
    {
        var user = Make.User();
        var companyRole = Make.RoleOf(ERoleScope.Company);

        user.AssignRoles([companyRole], "  C-7 ", Make.Now);

        user.CompanyId!.Value.Should().Be("C-7");
        user.ResolveScope([companyRole]).Should().Be(new AccessScope(ERoleScope.Company, "C-7"));
    }

    [Fact]
    public void a_blank_company_id_does_not_satisfy_a_company_role()
    {
        var user = Make.User();

        var act = () => user.AssignRoles([Make.RoleOf(ERoleScope.Company)], "   ", Make.Now);

        act.Should().Throw<CompanyRequiredForRoleException>();
    }

    [Fact]
    public void a_too_long_company_id_is_refused_on_assign()
    {
        var user = Make.User();

        var act = () => user.AssignRoles([Make.RoleOf(ERoleScope.Company)], new string('c', CompanyId.MaxLength + 1), Make.Now);

        act.Should().Throw<CompanyIdTooLongException>();
    }

    [Fact]
    public void a_global_role_drops_the_company_id()
    {
        var user = Make.User();
        user.AssignRoles([Make.RoleOf(ERoleScope.Company)], "C-7", Make.Now);

        user.AssignRoles([Make.RoleOf(ERoleScope.Global)], "C-7", Make.Now);

        user.CompanyId.Should().BeNull();
    }
}
