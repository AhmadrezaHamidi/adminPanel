using OmidBank.BackOffice.Identity.Core.Domain.Applications;
using OmidBank.BackOffice.Identity.Core.Domain.Applications.Exceptions;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.Applications.MappingProfile;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelUsers.MappingProfile;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>The Application a panel user is defined for (ApplicationName) and the user's link to it.</summary>
public class ApplicationTests
{
    [Fact]
    public void the_application_name_is_trimmed_and_lower_cased()
    {
        var application = Application.Register("  Facility ", " مدیریت تسهیلات ", Make.Now);

        application.Name.Should().Be("facility");
        application.Title.Should().Be("مدیریت تسهیلات");
        application.IsActive.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("has space")]
    [InlineData("فارسی")]
    public void an_invalid_application_name_is_refused(string? name)
    {
        var act = () => Application.Register(name, "عنوان", Make.Now);

        act.Should().Throw<ApplicationNameInvalidException>();
    }

    [Fact]
    public void a_title_is_required()
    {
        var act = () => Application.Register("facility", " ", Make.Now);

        act.Should().Throw<ApplicationTitleInvalidException>();
    }

    [Fact]
    public void activate_and_deactivate_report_whether_anything_changed()
    {
        var application = Application.Register("facility", "تسهیلات", Make.Now);

        application.Deactivate(Make.Now).Should().BeTrue();
        application.Deactivate(Make.Now).Should().BeFalse();
        application.Activate(Make.Now).Should().BeTrue();
    }

    [Fact]
    public void a_user_belongs_to_an_active_application()
    {
        var user = Make.User();
        var application = Application.Register("facility", "تسهیلات", Make.Now);

        user.AssignApplication(application, Make.Now);

        user.ApplicationId.Should().Be(application.BusinessId);
    }

    [Fact]
    public void an_inactive_application_takes_no_new_user()
    {
        var user = Make.User();
        var application = Application.Register("facility", "تسهیلات", Make.Now);
        application.Deactivate(Make.Now);

        var act = () => user.AssignApplication(application, Make.Now);

        act.Should().Throw<ApplicationInactiveException>();
        user.ApplicationId.Should().BeNull();
    }

    [Fact]
    public void the_application_and_the_users_link_survive_the_ef_mapping()
    {
        var application = Application.Register("facility", "تسهیلات", Make.Now);
        ApplicationEntityProfile.ToDomain(ApplicationEntityProfile.ToEntity(application)).Should().BeEquivalentTo(application);

        var user = Make.User();
        user.AssignApplication(application, Make.Now);
        var entity = PanelUserEntityProfile.ToEntity(user);

        entity.ApplicationId.Should().Be(application.BusinessId);
        PanelUserEntityProfile.ToDomain(entity).ApplicationId.Should().Be(application.BusinessId);
    }
}
