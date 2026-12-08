using OmidBank.Common.Data.Abstraction;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.Permissions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>
/// Domain fix 3 in the role form: a user cannot join an inactive role on the user form, but the role form may still
/// save an inactive role with its members. The members join while the role is active; it is switched off afterwards.
/// Domain fix 9: SetActive with the same status changes nothing.
/// </summary>
public class RoleServiceInactiveRoleTests
{
    private readonly IRolesCommandRepository _roles = Substitute.For<IRolesCommandRepository>();
    private readonly IRolesQueryRepository _rolesQuery = Substitute.For<IRolesQueryRepository>();
    private readonly IPermissionsCommandRepository _permissions = Substitute.For<IPermissionsCommandRepository>();
    private readonly IPanelUsersCommandRepository _users = Substitute.For<IPanelUsersCommandRepository>();
    private readonly IPanelSessionRevoker _revoker = Substitute.For<IPanelSessionRevoker>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly RoleService _service;
    private Role? _inserted;

    public RoleServiceInactiveRoleTests()
    {
        _permissions.RetrieveManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Permission>());
        _roles.RetrieveManyAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<Role>());
        _roles.InsertAsync(Arg.Do<Role>(role => _inserted = role), Arg.Any<CancellationToken>());
        _rolesQuery.MemberUserNamesAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<string>());
        _users.RetrieveMembersAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<PanelUser>());

        _service = new RoleService(_roles, _rolesQuery, _permissions, _users, _revoker,
            Substitute.For<ISecurityEventLog>(), Substitute.For<IRequestContext>(), _unitOfWork,
            new FixedTimeProvider(Make.Now.AddMinutes(10)), new SegregationOfDutiesPolicy<Guid>([]),
            Make.SignedInAdmin(_users, _roles));
    }

    private static PanelUser UserNamed(string name) => PanelUser.Register(
        UserName.Of(name), NationalCode.Of("0499370899"), Msisdn.Of("09121234567"),
        new PanelUserDetails(null, null, null, null, null), PlainPassword.Of(Make.TemporaryPassword), Make.Hasher, Make.Now);

    private void UsersAre(params PanelUser[] users) =>
        _users.RetrieveByUserNamesAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>()).Returns(users);

    private Role StoredRole(bool active, params PanelUser[] members)
    {
        var role = Make.RoleOf(ERoleScope.Global);
        foreach (var member in members)
            member.Join(role, [], Make.Now);
        if (!active)
            role.Deactivate(Make.Now);

        _roles.RetrieveAsync(role.BusinessId, Arg.Any<CancellationToken>()).Returns(role);
        _users.RetrieveMembersAsync(role.BusinessId, Arg.Any<CancellationToken>()).Returns(members);
        return role;
    }

    private static UpdateRoleRequest UpdateOf(Role role, bool isActive, params PanelUser[] members) => new()
    {
        Id = role.BusinessId,
        PersianTitle = role.PersianTitle,
        IsActive = isActive,
        UserNames = [.. members.Select(member => member.UserName.Value)]
    };

    // ── Create ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task an_inactive_role_can_be_created_with_its_members()
    {
        var first = UserNamed("m.karimi");
        var second = UserNamed("a.hamidi");
        UsersAre(first, second);

        var result = await _service.Create(new CreateRoleRequest
        {
            Kind = ERoleKind.Role,
            PersianTitle = "کارشناس اعتبار",
            Scope = ERoleScope.Global,
            IsActive = false,
            UserNames = ["m.karimi", "a.hamidi"]
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _inserted.Should().NotBeNull();
        _inserted!.IsActive.Should().BeFalse();
        first.IsMemberOf(_inserted.BusinessId).Should().BeTrue();
        second.IsMemberOf(_inserted.BusinessId).Should().BeTrue();
    }

    [Fact]
    public async Task an_inactive_group_can_be_created_with_its_members()
    {
        var member = UserNamed("m.karimi");
        UsersAre(member);

        var result = await _service.Create(new CreateRoleRequest
        {
            Kind = ERoleKind.Group,
            PersianTitle = "گروه حسابرسی",
            IsActive = false,
            UserNames = ["m.karimi"]
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _inserted!.IsActive.Should().BeFalse();
        member.IsMemberOf(_inserted.BusinessId).Should().BeTrue();
    }

    [Fact]
    public async Task an_active_role_is_created_active_with_its_members()
    {
        var member = UserNamed("m.karimi");
        UsersAre(member);

        var result = await _service.Create(new CreateRoleRequest
        {
            Kind = ERoleKind.Role,
            PersianTitle = "کارشناس اعتبار",
            UserNames = ["m.karimi"]
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _inserted!.IsActive.Should().BeTrue();
        member.IsMemberOf(_inserted.BusinessId).Should().BeTrue();
        await _revoker.Received(1).EndAllAsync(member, ESessionEndReason.AccessChanged, Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }

    // ── Update ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task switching_a_role_off_and_adding_a_member_in_one_save_works()
    {
        var existing = UserNamed("m.karimi");
        var newcomer = UserNamed("a.hamidi");
        var role = StoredRole(active: true, existing);
        UsersAre(existing, newcomer);

        var result = await _service.Update(UpdateOf(role, false, existing, newcomer), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        role.IsActive.Should().BeFalse();
        newcomer.IsMemberOf(role.BusinessId).Should().BeTrue();
        existing.IsMemberOf(role.BusinessId).Should().BeTrue();
        await _revoker.Received(1).EndAllAsync(existing, ESessionEndReason.AccessChanged, Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        await _revoker.Received(1).EndAllAsync(newcomer, ESessionEndReason.AccessChanged, Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
        await _roles.Received(1).UpdateAsync(role, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task an_inactive_role_that_stays_inactive_can_take_a_new_member()
    {
        var newcomer = UserNamed("a.hamidi");
        var role = StoredRole(active: false);
        UsersAre(newcomer);

        var result = await _service.Update(UpdateOf(role, false, newcomer), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        role.IsActive.Should().BeFalse();
        newcomer.IsMemberOf(role.BusinessId).Should().BeTrue();
    }

    [Fact]
    public async Task switching_an_inactive_role_on_keeps_it_active()
    {
        var newcomer = UserNamed("a.hamidi");
        var role = StoredRole(active: false);
        UsersAre(newcomer);

        var result = await _service.Update(UpdateOf(role, true, newcomer), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        role.IsActive.Should().BeTrue();
        newcomer.IsMemberOf(role.BusinessId).Should().BeTrue();
    }

    [Fact]
    public async Task a_member_left_out_of_an_inactive_role_leaves_it()
    {
        var leaving = UserNamed("m.karimi");
        var role = StoredRole(active: false, leaving);
        UsersAre();

        var result = await _service.Update(UpdateOf(role, false), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        leaving.IsMemberOf(role.BusinessId).Should().BeFalse();
        role.IsActive.Should().BeFalse();
    }

    // ── SetActive ────────────────────────────────────────────────────────────

    [Fact]
    public async Task the_same_status_again_saves_nothing_and_ends_no_session()
    {
        var member = UserNamed("m.karimi");
        var role = StoredRole(active: true, member);

        var result = await _service.SetActive(role.BusinessId, true, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _roles.DidNotReceiveWithAnyArgs().UpdateAsync(default!, default);
        await _unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
        await _revoker.DidNotReceiveWithAnyArgs().EndAllAsync(default!, default, default, default);
    }

    [Fact]
    public async Task switching_a_role_off_ends_the_members_sessions()
    {
        var member = UserNamed("m.karimi");
        var role = StoredRole(active: true, member);

        var result = await _service.SetActive(role.BusinessId, false, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        role.IsActive.Should().BeFalse();
        await _roles.Received(1).UpdateAsync(role, Arg.Any<CancellationToken>());
        await _revoker.Received(1).EndAllAsync(member, ESessionEndReason.AccessChanged, Arg.Any<DateTime>(), Arg.Any<CancellationToken>());
    }
}
