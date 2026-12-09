using FluentAssertions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.UnitTest.TestData;
using Xunit;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>Login review item 7: temporary password expiry and the same-admin lock after a mobile change.</summary>
public class TemporaryPasswordTests
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(48);

    private static PanelUser UserWithTemporaryPassword()
    {
        var user = Make.User();
        user.ResetPassword(PlainPassword.Of("Temp12345678"), Make.Hasher, Make.Now, Lifetime);
        return user;
    }

    [Fact]
    public void Reset_gives_the_password_an_expiry_that_ends_it()
    {
        var user = UserWithTemporaryPassword();

        user.TemporaryPasswordExpiresAt.Should().Be(Make.Now + Lifetime);
        user.IsTemporaryPasswordExpired(Make.Now.AddHours(47)).Should().BeFalse();
        user.IsTemporaryPasswordExpired(Make.Now.AddHours(48)).Should().BeTrue();
    }

    [Fact]
    public void Reset_without_a_lifetime_never_expires()
    {
        var user = Make.User();
        user.ResetPassword(PlainPassword.Of("Temp12345678"), Make.Hasher, Make.Now);

        user.IsTemporaryPasswordExpired(Make.Now.AddYears(5)).Should().BeFalse();
    }

    [Fact]
    public void Choosing_a_new_password_clears_the_expiry()
    {
        var user = UserWithTemporaryPassword();
        user.ReplaceTemporaryPassword(PlainPassword.Of("Chosen12345678"), Make.Hasher, Make.Now.AddHours(1));

        user.TemporaryPasswordExpiresAt.Should().BeNull();
        user.IsTemporaryPasswordExpired(Make.Now.AddDays(30)).Should().BeFalse();
    }

    [Fact]
    public void Changing_the_mobile_expires_a_pending_temporary_password()
    {
        var user = UserWithTemporaryPassword();
        var admin = Guid.NewGuid();
        var at = Make.Now.AddHours(1);

        user.ChangeIdentity(user.NationalCode, Msisdn.Of("09129999999"), at, admin);

        user.IsTemporaryPasswordExpired(at).Should().BeTrue();
        user.IdentityChangedBy.Should().Be(admin);
    }

    [Fact]
    public void The_admin_who_changed_the_identity_is_locked_out_of_a_reset_for_24_hours_but_another_admin_is_not()
    {
        var user = Make.User();
        var admin = Guid.NewGuid();
        user.ChangeIdentity(user.NationalCode, Msisdn.Of("09129999999"), Make.Now, admin);

        user.IdentityChangedRecentlyBy(admin, Make.Now.AddHours(23)).Should().BeTrue();
        user.IdentityChangedRecentlyBy(admin, Make.Now.AddHours(24)).Should().BeFalse();
        user.IdentityChangedRecentlyBy(Guid.NewGuid(), Make.Now.AddHours(1)).Should().BeFalse();
    }

    [Fact]
    public void Generated_passwords_are_valid_and_different_each_time()
    {
        var first = Core.ApplicationService.Services.PanelUsers.TemporaryPassword.Generate();
        var second = Core.ApplicationService.Services.PanelUsers.TemporaryPassword.Generate();

        first.Value.Should().HaveLength(12).And.NotBe(second.Value);
    }
}
