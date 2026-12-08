using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles;
using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles.Exceptions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

public class LoginThrottleTests
{
    [Fact]
    public void the_fifth_failure_locks_the_name_for_a_while()
    {
        var throttle = LoginThrottle.Start("M.Karimi", Make.Now);

        for (var i = 1; i < LoginThrottle.LockThreshold; i++)
            throttle.RecordFailure(Make.Now).Should().BeFalse();

        throttle.RecordFailure(Make.Now).Should().BeTrue();
        var act = () => throttle.EnsureAllowed(Make.Now.AddSeconds(5));
        act.Should().Throw<LoginThrottledException>();
        throttle.EnsureAllowed(Make.Now.AddSeconds(10));
    }

    [Fact]
    public void the_count_starts_again_after_the_window()
    {
        var throttle = LoginThrottle.Start("m.karimi", Make.Now);
        for (var i = 0; i < 10; i++)
            throttle.RecordFailure(Make.Now);

        var later = Make.Now.Add(LoginThrottle.Window).AddMinutes(1);
        throttle.EnsureAllowed(later);
        throttle.RecordFailure(later).Should().BeFalse();
    }

    [Fact]
    public void the_right_password_clears_the_count()
    {
        var throttle = LoginThrottle.Start("m.karimi", Make.Now);
        for (var i = 0; i < 5; i++)
            throttle.RecordFailure(Make.Now);

        throttle.Reset(Make.Now);

        throttle.EnsureAllowed(Make.Now);
    }

    [Fact]
    public void user_names_are_one_key_whatever_the_case()
    {
        var key = LoginThrottle.Normalize("  M.Karimi ");

        key.Should().Be(LoginThrottle.Normalize("m.karimi"));
        key.Should().HaveLength(44).And.NotContainEquivalentOf("karimi");
    }

    [Fact]
    public void the_key_never_holds_the_typed_text()
    {
        const string passwordInTheWrongField = "MyS3cretPass!";

        var key = LoginThrottle.Normalize(passwordInTheWrongField);

        key.Should().NotContainEquivalentOf(passwordInTheWrongField);
        key.Should().HaveLength(44, "Base64 of SHA-256 fits the existing column").And.NotBe(LoginThrottle.Normalize("other"));
        key.Length.Should().BeLessThanOrEqualTo(LoginThrottle.UserNameMaxLength);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void a_throttle_needs_a_key(string? key)
    {
        var act = () => LoginThrottle.Start(key!, Make.Now);

        act.Should().Throw<ArgumentException>();
    }
}
