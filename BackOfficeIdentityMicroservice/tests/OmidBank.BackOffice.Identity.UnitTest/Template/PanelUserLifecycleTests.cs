using OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Core.DomainService.Policies;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>Template: user lifecycle (StateMachine), dormant users, password expiry, segregation of duties.</summary>
public class PanelUserLifecycleTests
{
    private static readonly DateTime Later = Make.Now.AddMinutes(10);

    [Fact]
    public void an_active_user_can_be_suspended_and_cannot_log_in()
    {
        var user = Make.User();

        user.Suspend(Later).Should().BeTrue();

        user.Status.Should().Be(EPanelUserStatus.Suspended);
        user.IsActive.Should().BeFalse();
        user.ModifiedAt.Should().Be(Later);
        var act = user.EnsureCanLogIn;
        act.Should().Throw<PanelUserSuspendedException>();
    }

    [Fact]
    public void a_locked_user_gets_its_own_message()
    {
        var user = Make.User();
        user.Lock(Later);

        var act = user.EnsureCanLogIn;

        act.Should().Throw<PanelUserLockedException>();
    }

    [Fact]
    public void activate_lifts_a_suspension_or_a_lock()
    {
        var suspended = Make.User();
        suspended.Suspend(Make.Now);
        var locked = Make.User();
        locked.Lock(Make.Now);

        suspended.Activate(Later).Should().BeTrue();
        locked.Activate(Later).Should().BeTrue();

        suspended.IsActive.Should().BeTrue();
        locked.IsActive.Should().BeTrue();
    }

    [Fact]
    public void an_inactive_user_can_only_be_activated()
    {
        var user = Make.User();
        user.Deactivate(Make.Now);

        var suspend = () => user.Suspend(Later);
        var lockIt = () => user.Lock(Later);

        suspend.Should().Throw<StateTransitionInvalidException>();
        lockIt.Should().Throw<StateTransitionInvalidException>();
        user.Status.Should().Be(EPanelUserStatus.Inactive);
    }

    [Fact]
    public void a_locked_user_cannot_be_suspended_but_a_suspended_one_can_be_locked()
    {
        var locked = Make.User();
        locked.Lock(Make.Now);
        var suspended = Make.User();
        suspended.Suspend(Make.Now);

        var suspendLocked = () => locked.Suspend(Later);

        suspendLocked.Should().Throw<StateTransitionInvalidException>();
        suspended.Lock(Later).Should().BeTrue();
    }

    [Fact]
    public void the_same_status_again_is_a_no_op()
    {
        var user = Make.User();
        user.Suspend(Make.Now);

        user.Suspend(Later).Should().BeFalse();
        user.ModifiedAt.Should().Be(Make.Now);
    }

    [Fact]
    public void every_non_active_status_can_be_deactivated()
    {
        var suspended = Make.User();
        suspended.Suspend(Make.Now);
        var locked = Make.User();
        locked.Lock(Make.Now);

        suspended.Deactivate(Later).Should().BeTrue();
        locked.Deactivate(Later).Should().BeTrue();
    }

    // ── dormant users ────────────────────────────────────────────────────────

    [Fact]
    public void a_user_who_never_logged_in_is_suspended_after_the_idle_time()
    {
        var user = Make.User();
        var idle = TimeSpan.FromDays(90);

        user.SuspendIfDormant(idle, Make.Now.Add(idle).AddTicks(-1)).Should().BeFalse();
        user.SuspendIfDormant(idle, Make.Now.Add(idle)).Should().BeTrue();
        user.Status.Should().Be(EPanelUserStatus.Suspended);
    }

    [Fact]
    public void a_recent_login_keeps_the_user_active()
    {
        var user = Make.User();
        user.RecordLogin(Make.Now.AddDays(80));

        user.SuspendIfDormant(TimeSpan.FromDays(90), Make.Now.AddDays(100)).Should().BeFalse();
        user.IsActive.Should().BeTrue();
    }

    [Fact]
    public void a_dormant_check_leaves_non_active_users_alone()
    {
        var user = Make.User();
        user.Deactivate(Make.Now);

        user.SuspendIfDormant(TimeSpan.FromDays(1), Make.Now.AddDays(10)).Should().BeFalse();
        user.Status.Should().Be(EPanelUserStatus.Inactive);
    }

    // ── password expiry ──────────────────────────────────────────────────────

    [Fact]
    public void an_old_password_must_be_changed_at_the_next_login()
    {
        var user = Make.User();
        user.ReplaceTemporaryPassword(PlainPassword.Of("NewPass123"), Make.Hasher, Make.Now);
        var policy = new PasswordPolicy(TimeSpan.FromDays(90));

        user.RequirePasswordChangeIfExpired(policy, Make.Now.AddDays(89)).Should().BeFalse();
        user.RequirePasswordChangeIfExpired(policy, Make.Now.AddDays(90)).Should().BeTrue();
        user.MustChangePassword.Should().BeTrue();
        user.RequirePasswordChangeIfExpired(policy, Make.Now.AddDays(91)).Should().BeFalse("already required");
    }

    [Fact]
    public void a_policy_without_max_age_never_expires()
    {
        new PasswordPolicy(null).IsExpired(Make.Now, Make.Now.AddYears(10)).Should().BeFalse();
        PasswordPolicy.Default.MaxAge.Should().Be(TimeSpan.FromDays(90));
    }

    // ── segregation of duties ────────────────────────────────────────────────

    [Fact]
    public void conflicting_keys_are_found_in_any_order()
    {
        var requester = Guid.NewGuid();
        var approver = Guid.NewGuid();
        var viewer = Guid.NewGuid();
        var policy = new SegregationOfDutiesPolicy<Guid>([(requester, approver)]);

        policy.FindConflict([viewer, approver, requester]).Should().NotBeNull();
        policy.FindConflict([viewer, requester]).Should().BeNull();
        var act = () => policy.EnsureAllowed([approver, requester]);
        act.Should().Throw<SegregationOfDutiesViolatedException>();
    }

    [Fact]
    public void the_same_key_twice_is_not_a_conflict_with_itself()
    {
        var policy = new SegregationOfDutiesPolicy<string>([("credit.request", "credit.approve")]);

        var act = () => policy.EnsureAllowed(["credit.request", "credit.request", "report.read"]);

        act.Should().NotThrow();
    }
}
