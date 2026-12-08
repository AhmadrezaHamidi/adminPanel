using Microsoft.Extensions.Configuration;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>Template: SoD pairs come from <c>Sod:Conflicts</c> and are checked on the user's valid memberships.</summary>
public class SegregationOfDutiesWiringTests
{
    private static readonly Role Maker = Make.RoleOf(ERoleScope.Global);
    private static readonly Role Checker = Make.RoleOf(ERoleScope.Global);

    private static SegregationOfDutiesPolicy<Guid> FromSettings()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Sod:Conflicts:0:First"] = Maker.BusinessId.ToString(),
            ["Sod:Conflicts:0:Second"] = Checker.BusinessId.ToString(),
        }).Build();
        var options = config.GetSection(SodOptions.SectionName).Get<SodOptions>()!;
        return new SegregationOfDutiesPolicy<Guid>(options.Conflicts.Select(c => (c.First, c.Second)));
    }

    [Fact]
    public void the_conflicting_pair_from_settings_is_refused()
    {
        var user = Make.User();
        user.AssignRoles([Maker, Checker], null, Make.Now);

        var act = () => FromSettings().EnsureAllowed(user.ActiveRoleIdsAt(Make.Now));

        act.Should().Throw<SegregationOfDutiesViolatedException>();
    }

    [Fact]
    public void an_expired_membership_does_not_conflict()
    {
        var user = Make.User();
        user.AssignRoles([Maker], null, Make.Now, Make.Now.AddDays(1));
        user.Join(Checker, [Maker], Make.Now);

        var act = () => FromSettings().EnsureAllowed(user.ActiveRoleIdsAt(Make.Now.AddDays(2)));

        act.Should().NotThrow();
    }

    [Fact]
    public void no_settings_means_no_rule()
    {
        var policy = new SegregationOfDutiesPolicy<Guid>(new SodOptions().Conflicts.Select(c => (c.First, c.Second)));

        policy.FindConflict([Maker.BusinessId, Checker.BusinessId]).Should().BeNull();
    }
}
