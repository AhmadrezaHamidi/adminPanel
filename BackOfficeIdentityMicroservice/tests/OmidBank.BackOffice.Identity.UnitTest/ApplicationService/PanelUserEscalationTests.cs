using OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;
using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Applications;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Branches;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>
/// QA F-01, F-02, F-04 (ESC-01..08, USR-27, USR-41): an admin with admin.users.write only cannot make or take over a
/// superadmin, nor deactivate, reset or re-role their own account; a mobile change ends the user's sessions.
/// </summary>
public class PanelUserEscalationTests
{
    private readonly IPanelUsersCommandRepository _users = Substitute.For<IPanelUsersCommandRepository>();
    private readonly IRolesCommandRepository _roles = Substitute.For<IRolesCommandRepository>();
    private readonly IPanelSessionRevoker _revoker = Substitute.For<IPanelSessionRevoker>();
    private readonly ISecurityEventLog _securityLog = Substitute.For<ISecurityEventLog>();
    private readonly IPermissionsQueryRepository _permissionsQuery = Substitute.For<IPermissionsQueryRepository>();
    private readonly Dictionary<Guid, Role> _stored = [];
    private readonly Dictionary<Guid, string[]> _keys = [];
    private readonly Role _adminRole;
    private readonly Role _superRole;
    private readonly PanelUser _admin;
    private readonly PanelUserService _service;

    public PanelUserEscalationTests()
    {
        _adminRole = Stored("admin.users.write", "facility.contracts.view");
        _superRole = Stored("admin.users.write", "admin.roles.write", "facility.contracts.view");
        _roles.RetrieveManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IReadOnlyCollection<Guid>>().Where(_stored.ContainsKey).Select(id => _stored[id]).ToList());
        _permissionsQuery.ActiveKeysAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<IReadOnlyCollection<Guid>>().Where(_keys.ContainsKey)
                .SelectMany(id => _keys[id].Select(key => new RolePermissionKey(id, key))).ToList());

        _admin = UserWith("qa.admin", "0013542419", "09121111111", _adminRole);
        _service = new PanelUserService(_users, Substitute.For<IPanelUsersQueryRepository>(), _roles, _revoker,
            Substitute.For<IIdentityVerifier>(), Make.Hasher, Make.Sms(), Substitute.For<ISecurityEventLog>(),
            Options.Create(new PanelUserOptions { ShahkarEnabled = false }), Substitute.For<IUnitOfWork>(),
            new FixedTimeProvider(Make.Now.AddMinutes(10)), new SegregationOfDutiesPolicy<Guid>([]),
            Substitute.For<IApplicationsCommandRepository>(), Substitute.For<IBranchesCommandRepository>(),
            Make.SignedInAdmin(_users, _roles, _admin, _permissionsQuery), Substitute.For<IUserNotifier>());
    }

    private Role Stored(params string[] keys)
    {
        var role = Make.RoleOf(ERoleScope.Global);
        _stored[role.Id] = role;
        _keys[role.Id] = keys;
        return role;
    }

    private PanelUser UserWith(string userName, string nationalCode, string mobile, Role role)
    {
        var user = PanelUser.Register(UserName.Of(userName), NationalCode.Of(nationalCode), Msisdn.Of(mobile),
            new PanelUserDetails(null, null, null, null, null), PlainPassword.Of(Make.TemporaryPassword), Make.Hasher, Make.Now);
        user.AssignRoles([role], null, Make.Now);
        _users.RetrieveAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }

    private PanelUser Super() => UserWith("qa.super", "0499370899", "09122222222", _superRole);

    private static void ShouldBeRefused<T>(OmidBank.Common.Models.Read.Results.Result<T> result) =>
        result.IsSuccess.Should().BeFalse();

    [Fact]
    public async Task an_admin_cannot_give_themselves_the_superadmin_role()
    {
        var result = await _service.ChangeRoles(new ChangePanelUserRolesRequest
        {
            Id = _admin.Id, RoleIds = [_adminRole.Id, _superRole.Id]
        }, CancellationToken.None);

        ShouldBeRefused(result);
        _admin.IsMemberOf(_superRole.Id).Should().BeFalse();
    }

    [Fact]
    public async Task an_admin_cannot_give_another_user_a_role_above_their_own()
    {
        var other = UserWith("qa.other", "0499370899", "09123333333", _adminRole);

        var result = await _service.ChangeRoles(new ChangePanelUserRolesRequest
        {
            Id = other.Id, RoleIds = [_superRole.Id]
        }, CancellationToken.None);

        ShouldBeRefused(result);
        other.IsMemberOf(_superRole.Id).Should().BeFalse();
    }

    [Fact]
    public async Task an_admin_cannot_create_a_superadmin()
    {
        var result = await _service.Create(new CreatePanelUserRequest
        {
            UserName = "qa.new.super", NationalCode = "0499370899", MobileNumber = "09124444444",
            Password = Make.TemporaryPassword, RoleIds = [_superRole.Id]
        }, CancellationToken.None);

        ShouldBeRefused(result);
        await _users.DidNotReceiveWithAnyArgs().InsertAsync(default!, default);
    }

    [Fact]
    public async Task an_admin_cannot_move_a_superadmins_mobile_reset_their_password_deactivate_or_log_them_out()
    {
        var super = Super();

        ShouldBeRefused(await _service.Update(new UpdatePanelUserRequest
        {
            Id = super.Id, NationalCode = "0499370899", MobileNumber = "09125555555"
        }, CancellationToken.None));
        ShouldBeRefused(await _service.ResetPassword(new ResetPanelUserPasswordRequest
        {
            Id = super.Id, NewPassword = "Taken1234x"
        }, CancellationToken.None));
        ShouldBeRefused(await _service.SetActive(super.Id, false, CancellationToken.None));
        ShouldBeRefused(await _service.RevokeSessions(super.Id, CancellationToken.None));

        super.Mobile.Value.Should().Be("09122222222");
        super.IsActive.Should().BeTrue();
        await _revoker.DidNotReceiveWithAnyArgs().EndAllAsync(default!, default, default, default);
    }

    [Fact]
    public async Task an_admin_cannot_deactivate_reset_or_re_role_their_own_account()
    {
        ShouldBeRefused(await _service.SetActive(_admin.Id, false, CancellationToken.None));
        ShouldBeRefused(await _service.ResetPassword(new ResetPanelUserPasswordRequest
        {
            Id = _admin.Id, NewPassword = "Taken1234x"
        }, CancellationToken.None));
        ShouldBeRefused(await _service.ChangeRoles(new ChangePanelUserRolesRequest
        {
            Id = _admin.Id, RoleIds = [_adminRole.Id]
        }, CancellationToken.None));

        _admin.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task changing_a_users_mobile_ends_their_sessions()
    {
        var user = UserWith("qa.plain", "0499370899", "09126666666", _adminRole);

        var result = await _service.Update(new UpdatePanelUserRequest
        {
            Id = user.Id, NationalCode = "0499370899", MobileNumber = "09127777777"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _revoker.Received(1).EndAllAsync(user, ESessionEndReason.AccessChanged, Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task changing_a_users_mobile_logs_the_masked_old_and_new_numbers()
    {
        var user = UserWith("qa.mobile", "0499370899", "09126666666", _adminRole);

        (await _service.Update(new UpdatePanelUserRequest
        {
            Id = user.Id, NationalCode = "0499370899", MobileNumber = "09127777777"
        }, CancellationToken.None)).IsSuccess.Should().BeTrue();

        await _securityLog.Received(1).AddAsync(ESecurityEventType.MobileChanged, true, user.Id, "qa.mobile",
            "***6666 -> ***7777", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task changing_only_the_national_code_logs_no_mobile_event()
    {
        var user = UserWith("qa.code", "0499370899", "09126666666", _adminRole);

        (await _service.Update(new UpdatePanelUserRequest
        {
            Id = user.Id, NationalCode = "0013542419", MobileNumber = "09126666666"
        }, CancellationToken.None)).IsSuccess.Should().BeTrue();

        await _securityLog.DidNotReceive().AddAsync(ESecurityEventType.MobileChanged, Arg.Any<bool>(),
            Arg.Any<Guid?>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task a_superadmin_may_still_manage_another_superadmin()
    {
        var super = Super();
        var service = new PanelUserService(_users, Substitute.For<IPanelUsersQueryRepository>(), _roles, _revoker,
            Substitute.For<IIdentityVerifier>(), Make.Hasher, Make.Sms(), Substitute.For<ISecurityEventLog>(),
            Options.Create(new PanelUserOptions { ShahkarEnabled = false }), Substitute.For<IUnitOfWork>(),
            new FixedTimeProvider(Make.Now.AddMinutes(10)), new SegregationOfDutiesPolicy<Guid>([]),
            Substitute.For<IApplicationsCommandRepository>(), Substitute.For<IBranchesCommandRepository>(),
            Make.SignedInAdmin(_users, _roles, UserWith("qa.super2", "0013542419", "09128888888", _superRole), _permissionsQuery), Substitute.For<IUserNotifier>());

        (await service.SetActive(super.Id, false, CancellationToken.None)).IsSuccess.Should().BeTrue();
        (await service.ChangeRoles(new ChangePanelUserRolesRequest
        {
            Id = _admin.Id, RoleIds = [_superRole.Id]
        }, CancellationToken.None)).IsSuccess.Should().BeTrue();
    }
}
