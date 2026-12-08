using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelUsers.MappingProfile;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>Template: the new lifecycle states are stored as their numbers (no migration) and read back unchanged.</summary>
public class PanelUserStatusMappingTests
{
    [Theory]
    [InlineData(EPanelUserStatus.Suspended, 3)]
    [InlineData(EPanelUserStatus.Locked, 4)]
    public void a_lifecycle_state_survives_the_ef_mapping(EPanelUserStatus status, int stored)
    {
        var user = Make.User();
        if (status == EPanelUserStatus.Suspended)
            user.Suspend(Make.Now);
        else
            user.Lock(Make.Now);

        var entity = PanelUserEntityProfile.ToEntity(user);
        var back = PanelUserEntityProfile.ToDomain(entity);

        entity.Status.Should().Be(stored);
        back.Status.Should().Be(status);
        back.IsActive.Should().BeFalse();
    }
}
