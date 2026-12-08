using OmidBank.BackOffice.Identity.Core.Domain.Permissions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

/// <summary>Domain fix 9: Activate/Deactivate report whether the status changed; the same status again changes nothing.</summary>
public class StatusChangeTests
{
    private static readonly DateTime Later = Make.Now.AddMinutes(10);

    private static Permission PermissionOf(bool active) =>
        Permission.Register(null, "فهرست کاربران", null, null, null, null, null, false, active, Make.Now);

    // ── PanelUser ────────────────────────────────────────────────────────────

    [Fact]
    public void deactivating_an_active_user_changes_it()
    {
        var user = Make.User();

        user.Deactivate(Later).Should().BeTrue();

        user.IsActive.Should().BeFalse();
        user.ModifiedAt.Should().Be(Later);
    }

    [Fact]
    public void deactivating_an_inactive_user_is_a_no_op()
    {
        var user = Make.User();
        user.Deactivate(Make.Now);

        user.Deactivate(Later).Should().BeFalse();

        user.IsActive.Should().BeFalse();
        user.ModifiedAt.Should().Be(Make.Now);
    }

    [Fact]
    public void activating_an_active_user_is_a_no_op()
    {
        var user = Make.User();

        user.Activate(Later).Should().BeFalse();

        user.ModifiedAt.Should().Be(Make.Now);
    }

    [Fact]
    public void activating_an_inactive_user_changes_it()
    {
        var user = Make.User();
        user.Deactivate(Make.Now);

        user.Activate(Later).Should().BeTrue();

        user.IsActive.Should().BeTrue();
        user.ModifiedAt.Should().Be(Later);
    }

    // ── Role ─────────────────────────────────────────────────────────────────

    [Fact]
    public void a_role_reports_only_real_status_changes()
    {
        var role = Make.RoleOf(ERoleScope.Global);

        role.Activate(Later).Should().BeFalse();
        role.ModifiedAt.Should().Be(Make.Now);

        role.Deactivate(Later).Should().BeTrue();
        role.IsActive.Should().BeFalse();
        role.ModifiedAt.Should().Be(Later);

        role.Deactivate(Later.AddMinutes(1)).Should().BeFalse();
        role.ModifiedAt.Should().Be(Later);

        role.Activate(Later.AddMinutes(2)).Should().BeTrue();
        role.IsActive.Should().BeTrue();
    }

    // ── Permission ───────────────────────────────────────────────────────────

    [Fact]
    public void a_permission_reports_only_real_status_changes()
    {
        var permission = PermissionOf(active: true);

        permission.Activate(Later).Should().BeFalse();
        permission.ModifiedAt.Should().Be(Make.Now);

        permission.Deactivate(Later).Should().BeTrue();
        permission.Status.Should().Be(EPermissionStatus.Inactive);
        permission.ModifiedAt.Should().Be(Later);

        permission.Deactivate(Later.AddMinutes(1)).Should().BeFalse();
        permission.ModifiedAt.Should().Be(Later);
    }

    [Fact]
    public void an_inactive_permission_can_be_activated()
    {
        var permission = PermissionOf(active: false);

        permission.Activate(Later).Should().BeTrue();

        permission.Status.Should().Be(EPermissionStatus.Active);
    }
}
