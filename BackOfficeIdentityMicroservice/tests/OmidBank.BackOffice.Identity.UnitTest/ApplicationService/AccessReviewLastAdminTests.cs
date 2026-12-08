using OmidBank.Common.Data.Abstraction;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.AccessReviews;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.AccessReviews;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.AccessReviews;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>QA F-03: closing a review never removes the last user who can manage users and roles.</summary>
public class AccessReviewLastAdminTests
{
    private readonly IAccessReviewsCommandRepository _reviews = Substitute.For<IAccessReviewsCommandRepository>();
    private readonly IPanelUsersCommandRepository _users = Substitute.For<IPanelUsersCommandRepository>();
    private readonly IPanelUsersQueryRepository _usersQuery = Substitute.For<IPanelUsersQueryRepository>();
    private readonly ISecurityEventLog _securityLog = Substitute.For<ISecurityEventLog>();
    private readonly AccessReviewService _service;
    private readonly Role _superRole = Make.RoleOf(ERoleScope.Global);

    public AccessReviewLastAdminTests()
    {
        var roles = Substitute.For<IRolesCommandRepository>();
        roles.RetrieveManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Role>());
        var context = Substitute.For<IRequestContext>();
        context.CurrentUserId.Returns(Guid.NewGuid());
        _service = new AccessReviewService(_reviews, _users, _usersQuery, Substitute.For<IPermissionsQueryRepository>(), context,
            Substitute.For<IUnitOfWork>(), new FixedTimeProvider(Make.Now.AddMinutes(10)),
            Make.SignedInAdmin(_users, roles), _securityLog);
    }

    private PanelUser Admin()
    {
        var user = Make.User();
        user.AssignRoles([_superRole], null, Make.Now);
        _users.RetrieveAsync(user.BusinessId, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }

    private AccessReview Revoked(PanelUser user)
    {
        var review = AccessReview.Open("t", [(user.BusinessId, _superRole.BusinessId)], Guid.NewGuid(), TimeSpan.FromDays(7), Make.Now);
        _reviews.RetrieveAsync(review.BusinessId, Arg.Any<CancellationToken>()).Returns(review);
        return review;
    }

    [Fact]
    public async Task the_last_access_admin_keeps_the_membership_and_the_skip_is_logged()
    {
        var admin = Admin();
        var review = Revoked(admin);
        _usersQuery.ActiveHolderIdsAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([admin.BusinessId]);

        (await _service.Close(review.BusinessId, CancellationToken.None)).IsSuccess.Should().BeTrue();

        admin.IsMemberOf(_superRole.BusinessId).Should().BeTrue();
        await _securityLog.Received(1).AddAsync(ESecurityEventType.AdminAction, false, admin.BusinessId, Arg.Any<string?>(),
            Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task an_access_admin_who_is_not_the_last_one_loses_the_membership()
    {
        var admin = Admin();
        var review = Revoked(admin);
        _usersQuery.ActiveHolderIdsAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns([admin.BusinessId, Guid.NewGuid()]);

        (await _service.Close(review.BusinessId, CancellationToken.None)).IsSuccess.Should().BeTrue();

        admin.IsMemberOf(_superRole.BusinessId).Should().BeFalse();
    }
}
