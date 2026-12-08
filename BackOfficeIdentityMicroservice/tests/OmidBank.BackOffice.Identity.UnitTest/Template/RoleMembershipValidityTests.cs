using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelUsers.MappingProfile;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>Template: temporary role membership (ValidUntil); an expired membership gives no access.</summary>
public class RoleMembershipValidityTests
{
    private static readonly DateTime Until = Make.Now.AddDays(7);

    [Fact]
    public void a_membership_gives_access_until_its_end_and_not_after()
    {
        var user = Make.User();
        var role = Make.RoleOf(ERoleScope.Global);
        user.Join(role, [], Make.Now, Until);

        user.ActiveRoleIdsAt(Until.AddTicks(-1)).Should().Equal(role.BusinessId);
        user.ActiveRoleIdsAt(Until).Should().BeEmpty();
        user.IsMemberOf(role.BusinessId).Should().BeTrue("an expired membership stays until it is removed or renewed");
    }

    [Fact]
    public void a_membership_without_an_end_never_expires()
    {
        var user = Make.User();
        var role = Make.RoleOf(ERoleScope.Global);
        user.AssignRoles([role], null, Make.Now);

        user.ActiveRoleIdsAt(Make.Now.AddYears(50)).Should().Equal(role.BusinessId);
    }

    [Fact]
    public void an_end_in_the_past_is_refused()
    {
        var user = Make.User();

        var act = () => user.AssignRoles([Make.RoleOf(ERoleScope.Global)], null, Make.Now, Make.Now);

        act.Should().Throw<ValidityPeriodInvalidException>();
    }

    [Fact]
    public void joining_again_renews_the_end()
    {
        var user = Make.User();
        var role = Make.RoleOf(ERoleScope.Global);
        user.Join(role, [], Make.Now, Until);

        user.Join(role, [], Until.AddDays(1), Until.AddDays(30));

        user.Roles.Should().ContainSingle().Which.ValidUntil.Should().Be(Until.AddDays(30));
        user.ActiveRoleIdsAt(Until.AddDays(2)).Should().Equal(role.BusinessId);
    }

    [Fact]
    public void an_expired_branch_role_no_longer_needs_a_branch()
    {
        var user = Make.User("1001");
        var branchRole = Make.RoleOf(ERoleScope.Branch);
        user.AssignRoles([branchRole], null, Make.Now, Until);
        var noBranch = new PanelUserDetails("مهسا کریمی", null, null, null, null);

        var whileActive = () => user.ChangeProfile(noBranch, [branchRole], Until.AddTicks(-1));
        whileActive.Should().Throw<BranchRequiredForRoleException>();

        var afterEnd = () => user.ChangeProfile(noBranch, [branchRole], Until);
        afterEnd.Should().NotThrow();
    }

    [Fact]
    public void the_end_survives_the_ef_mapping_and_an_update_in_place()
    {
        var user = Make.User();
        var role = Make.RoleOf(ERoleScope.Global);
        user.Join(role, [], Make.Now, Until);

        var entity = PanelUserEntityProfile.ToEntity(user);
        PanelUserEntityProfile.ToDomain(entity).Roles.Should().ContainSingle().Which.ValidUntil.Should().Be(Until);

        user.Join(role, [], Make.Now, null);
        PanelUserEntityProfile.Apply(entity, user);
        entity.Roles.Should().ContainSingle().Which.ValidUntil.Should().BeNull();
    }
}
