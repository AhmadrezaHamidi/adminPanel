using IdentityService.Application.Authorization;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.SetPanelUserActive;
using IdentityService.Application.Handler.Admin.UserManagementPanel.CQS.Commands.UpdatePanelUserAssignments;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using OmidBank.Common.JwtHelper;
using static IdentityService.Application.Tests.Build;
using Keys = IdentityService.Domain.Authorization.AdminPermissionKeys;

namespace IdentityService.Application.Tests;

/// <summary>
/// داستان‌های کاربری سند که سمت Identity اجرا می‌شوند، از Handler واقعی تا PanelSessionResolver (همان چکی که Facility صدا می‌زند).
/// </summary>
public class UserStoryTests
{
    private const string Token = "branch-user-token";

    /// <summary>نشست کاربر هدف روی همان Entity که Handler تغییر می‌دهد.</summary>
    private static (PanelSessionResolver Resolver, Mock<IPanelSessionStore> Sessions) SessionFor(PanelUserEntity target)
    {
        var jwt = new Mock<IJwtService>();
        jwt.Setup(j => j.ValidateToken(Token)).Returns((true, "", new TokenClaims { UserId = target.Id }));
        var provider = new Mock<IPermissionProvider>();
        provider.Setup(p => p.GetAsync(target.Id, default)).ReturnsAsync(() =>
            target.IsActive ? new CurrentPanelUser(target.Id, target.UserName, EffectivePermissions.Build(target)) : null);
        var sessions = new Mock<IPanelSessionStore>();
        sessions.Setup(s => s.Get(Token)).Returns(new PanelSession(target.Id, target.PermissionVersion)); // ورود الان
        return (new PanelSessionResolver(jwt.Object, provider.Object, sessions.Object), sessions);
    }

    [Fact]
    public async Task Acceptance6_ChangingUserAccess_LogsUserOut_AndNewLoginSeesNewScope()
    {
        var oldRole = Role(AccessScopeType.Branch, "facility.credit-approval.view");
        var target = User(2, (oldRole, AccessScope.ForBranch("150002")));
        var (resolver, sessions) = SessionFor(target);
        Assert.True((await resolver.ResolveAsync(Token, default)).IsValid);

        // ادمین شعبهٔ کاربر را به ۱۵۰۰۰۳ تغییر می‌دهد
        var m = new Mocks().As(Actor(1, Keys.UsersAssign, "facility.credit-approval.view")).WithUser(target).WithRoles(oldRole);
        var handler = new UpdatePanelUserAssignmentsCommandHandler(m.Users.Object, m.Resolver, m.LastAdmin, m.Read.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);
        var result = await handler.Handle(new UpdatePanelUserAssignmentsCommand
        {
            Id = 2, RowVersion = Build.Token(target.RowVersion),
            Assignments = [new RoleAssignmentInput { RoleId = oldRole.Id, Scope = Scope(AccessScope.ForBranch("150003")) }],
        }, default);
        Assert.True(result.IsSuccess);

        // نشست قبلی باطل است (معیار ۶)
        Assert.Equal(PanelSessionFailure.SessionRevoked, (await resolver.ResolveAsync(Token, default)).Failure);

        // ورود دوباره ← دامنهٔ جدید
        sessions.Setup(s => s.Get(Token)).Returns(new PanelSession(target.Id, target.PermissionVersion));
        var now = (await resolver.ResolveAsync(Token, default)).User!;
        Assert.True(now.Permissions.Can("facility.credit-approval.view", new ResourceScope("150003", null)));
        Assert.False(now.Permissions.Can("facility.credit-approval.view", new ResourceScope("150002", null)));
    }

    [Fact]
    public async Task US_DigitalBranch_DeactivatingUser_EndsSessionImmediately()
    {
        var target = User(2, (Role(AccessScopeType.Global, "facility.loans.view"), AccessScope.Global));
        var (resolver, _) = SessionFor(target);
        var m = new Mocks().As(Actor(1, Keys.UsersWrite)).WithUser(target).OtherGlobalAdmins(1);

        await new SetPanelUserActiveCommandHandler(m.Users.Object, m.LastAdmin, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock)
            .Handle(new SetPanelUserActiveCommand { Id = 2, IsActive = false }, default);

        Assert.Equal(PanelSessionFailure.UserInactive, (await resolver.ResolveAsync(Token, default)).Failure);
    }

    [Fact]
    public async Task US_A3_BranchManagerCannotGrantAccessOutsideOwnBranch()
    {
        var role = Role(AccessScopeType.Branch, "facility.companies.view");
        var actor = ActorFrom(User(1,
            (Role(AccessScopeType.Global, Keys.UsersAssign), AccessScope.Global),
            (Role(AccessScopeType.Branch, "facility.companies.view"), AccessScope.ForBranch("150002"))));
        var target = User(2);
        var m = new Mocks().As(actor).WithUser(target).WithRoles(role);
        var handler = new UpdatePanelUserAssignmentsCommandHandler(m.Users.Object, m.Resolver, m.LastAdmin, m.Read.Object, m.Current.Object, m.Audit.Object, m.UnitOfWork.Object, m.Clock);

        var other = await handler.Handle(new UpdatePanelUserAssignmentsCommand
        {
            Id = 2, RowVersion = Build.Token(target.RowVersion),
            Assignments = [new RoleAssignmentInput { RoleId = role.Id, Scope = Scope(AccessScope.ForBranch("150003")) }],
        }, default);
        Assert.False(other.IsSuccess);

        var own = await handler.Handle(new UpdatePanelUserAssignmentsCommand
        {
            Id = 2, RowVersion = Build.Token(target.RowVersion),
            Assignments = [new RoleAssignmentInput { RoleId = role.Id, Scope = Scope(AccessScope.ForBranch("150002")) }],
        }, default);
        Assert.True(own.IsSuccess);
    }
}
