using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;

namespace OmidBank.BackOffice.Identity.UnitTest.DomainService;

/// <summary>QA F-01..F-04: nobody grants or manages more panel (admin.*) access than they hold.</summary>
public class AccessAuthorityPolicyTests
{
    private static HashSet<string> Keys(params string[] keys) => new(keys, StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void an_admin_key_the_actor_lacks_cannot_be_granted()
    {
        FluentActions.Invoking(() => AccessAuthorityPolicy.EnsureMayGrant(Keys("admin.users.write"),
                ["admin.users.write", "admin.roles.write"]))
            .Should().Throw<AccessGrantBeyondOwnException>();
        FluentActions.Invoking(() => AccessAuthorityPolicy.EnsureMayGrant(Keys("admin.users.write", "admin.roles.write"),
                ["ADMIN.users.write", "admin.roles.write"]))
            .Should().NotThrow();
    }

    [Fact]
    public void keys_of_other_services_are_granted_freely()
    {
        FluentActions.Invoking(() => AccessAuthorityPolicy.EnsureMayGrant(Keys("admin.users.write"),
                ["facility.contracts.view", "sample.reports.read", null]))
            .Should().NotThrow();
    }

    [Fact]
    public void a_user_with_an_admin_key_the_actor_lacks_cannot_be_managed_by_them()
    {
        FluentActions.Invoking(() => AccessAuthorityPolicy.EnsureMayManage(Keys("admin.users.write"),
                ["admin.users.write", "admin.roles.write"]))
            .Should().Throw<PanelUserOutranksActorException>();
        FluentActions.Invoking(() => AccessAuthorityPolicy.EnsureMayManage(Keys("admin.users.write", "admin.roles.write"),
                ["admin.users.write", "admin.roles.write"]))
            .Should().NotThrow("a superadmin may manage another superadmin");
        FluentActions.Invoking(() => AccessAuthorityPolicy.EnsureMayManage(Keys("admin.users.write"), ["facility.contracts.view"]))
            .Should().NotThrow();
    }

    [Fact]
    public void an_admin_cannot_target_their_own_account()
    {
        var me = Guid.NewGuid();

        FluentActions.Invoking(() => AccessAuthorityPolicy.EnsureNotSelf(me, me)).Should().Throw<PanelUserSelfChangeException>();
        FluentActions.Invoking(() => AccessAuthorityPolicy.EnsureNotSelf(me, Guid.NewGuid())).Should().NotThrow();
    }
}
