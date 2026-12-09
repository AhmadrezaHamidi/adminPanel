using OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;
using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelUsers;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Applications;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Branches;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.DomainService.Permissions;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>Domain fix 9 in the services: setting the same status again logs nothing, ends no session and saves nothing.</summary>
public class SetActiveNoOpTests
{
    private readonly IPanelUsersCommandRepository _users = Substitute.For<IPanelUsersCommandRepository>();
    private readonly IRolesCommandRepository _roles = Substitute.For<IRolesCommandRepository>();
    private readonly IPanelSessionRevoker _revoker = Substitute.For<IPanelSessionRevoker>();
    private readonly ISecurityEventLog _securityLog = Substitute.For<ISecurityEventLog>();
    private readonly IPermissionsCommandRepository _permissions = Substitute.For<IPermissionsCommandRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly PanelUserService _userService;
    private readonly PermissionService _permissionService;

    public SetActiveNoOpTests()
    {
        _roles.RetrieveManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Role>());
        var clock = new FixedTimeProvider(Make.Now.AddMinutes(10));

        _userService = new PanelUserService(_users, Substitute.For<IPanelUsersQueryRepository>(), _roles, _revoker,
            Substitute.For<IIdentityVerifier>(), Make.Hasher, Make.Sms(), _securityLog, Options.Create(new PanelUserOptions()),
            _unitOfWork, clock, new SegregationOfDutiesPolicy<Guid>([]), Substitute.For<IApplicationsCommandRepository>(),
            Substitute.For<IBranchesCommandRepository>(), Make.SignedInAdmin(_users, _roles), Substitute.For<IUserNotifier>());
        _permissionService = new PermissionService(_permissions, Substitute.For<IPermissionsQueryRepository>(),
            new PermissionHierarchyPolicy(), _unitOfWork, clock);
    }

    private PanelUser StoredUser(bool active)
    {
        var user = Make.User();
        if (!active)
            user.Deactivate(Make.Now);
        _users.RetrieveAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }

    private Permission StoredPermission(bool active)
    {
        var permission = Permission.Register(null, "فهرست کاربران", null, null, null, null, null, false, active, Make.Now);
        _permissions.RetrieveAsync(permission.Id, Arg.Any<CancellationToken>()).Returns(permission);
        return permission;
    }

    [Fact]
    public async Task deactivating_an_inactive_user_logs_nothing_and_ends_no_session()
    {
        var user = StoredUser(active: false);

        var result = await _userService.SetActive(user.Id, false, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _revoker.DidNotReceiveWithAnyArgs().EndAllAsync(default!, default, default, default);
        await _securityLog.DidNotReceiveWithAnyArgs().AddAsync(default, default, default, default, default, default);
        user.ModifiedAt.Should().Be(Make.Now);
    }

    [Fact]
    public async Task activating_an_active_user_logs_nothing()
    {
        var user = StoredUser(active: true);

        var result = await _userService.SetActive(user.Id, true, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _securityLog.DidNotReceiveWithAnyArgs().AddAsync(default, default, default, default, default, default);
    }

    [Fact]
    public async Task deactivating_an_active_user_ends_its_sessions_and_logs_it()
    {
        var user = StoredUser(active: true);

        var result = await _userService.SetActive(user.Id, false, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        user.IsActive.Should().BeFalse();
        await _revoker.Received(1).EndAllAsync(user, ESessionEndReason.UserDeactivated, Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        await _securityLog.Received(1).AddAsync(ESecurityEventType.UserStatusChanged, true, user.Id,
            user.UserName.Value, "deactivated", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task activating_an_inactive_user_logs_it_and_ends_no_session()
    {
        var user = StoredUser(active: false);

        await _userService.SetActive(user.Id, true, CancellationToken.None);

        await _revoker.DidNotReceiveWithAnyArgs().EndAllAsync(default!, default, default, default);
        await _securityLog.Received(1).AddAsync(ESecurityEventType.UserStatusChanged, true, user.Id,
            user.UserName.Value, "activated", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task the_same_permission_status_again_is_not_saved()
    {
        var permission = StoredPermission(active: true);

        var result = await _permissionService.SetActive(permission.Id, true, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _permissions.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task a_new_permission_status_is_saved()
    {
        var permission = StoredPermission(active: true);

        var result = await _permissionService.SetActive(permission.Id, false, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        permission.Status.Should().Be(EPermissionStatus.Inactive);
        await _permissions.Received(1).UpdateAsync(permission, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
