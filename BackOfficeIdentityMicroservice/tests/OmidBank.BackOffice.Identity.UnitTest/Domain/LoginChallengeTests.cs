using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

public class LoginChallengeTests
{
    private static LoginChallenge OpenForUserWithFinalPassword()
    {
        var user = Make.User();
        user.ReplaceTemporaryPassword(PlainPassword.Of("NewPass123"), Make.Hasher, Make.Now);
        return LoginChallenge.Open(user, Make.Browser, Make.Now);
    }

    [Fact]
    public void password_change_is_refused_before_the_right_code()
    {
        var challenge = LoginChallenge.Open(Make.User(), Make.Browser, Make.Now);
        challenge.SendCode(OtpCode.Of("123456"), Make.Browser, Make.Now);

        var act = () => challenge.MarkPasswordChanged(Make.Browser, Make.Now);
        act.Should().Throw<LoginOtpRequiredException>();

        challenge.Verify("000000", Make.Browser, Make.Now).Should().Be(ELoginChallengeVerification.Wrong);
        act.Should().Throw<LoginOtpRequiredException>("a wrong code does not unlock the password change");
    }

    [Fact]
    public void the_right_code_of_a_temporary_password_only_allows_the_password_change_once()
    {
        var challenge = LoginChallenge.Open(Make.User(), Make.Browser, Make.Now);
        challenge.SendCode(OtpCode.Of("123456"), Make.Browser, Make.Now);

        challenge.Verify("123456", Make.Browser, Make.Now).Should().Be(ELoginChallengeVerification.PasswordChangeRequired);
        challenge.Status.Should().Be(ELoginChallengeStatus.CodeVerified);

        var otherDevice = () => challenge.MarkPasswordChanged(Make.OtherBrowser, Make.Now);
        otherDevice.Should().Throw<LoginChallengeExpiredException>();
        var late = () => challenge.MarkPasswordChanged(Make.Browser, Make.Now.Add(LoginChallenge.Lifetime));
        late.Should().Throw<LoginChallengeExpiredException>();

        challenge.MarkPasswordChanged(Make.Browser, Make.Now.AddSeconds(5));
        challenge.Status.Should().Be(ELoginChallengeStatus.Completed);
        var again = () => challenge.MarkPasswordChanged(Make.Browser, Make.Now.AddSeconds(6));
        again.Should().Throw<LoginChallengeExpiredException>();
    }

    [Fact]
    public void the_right_code_completes_the_challenge_once()
    {
        var challenge = OpenForUserWithFinalPassword();
        challenge.SendCode(OtpCode.Of("123456"), Make.Browser, Make.Now);

        challenge.Verify("123456", Make.Browser, Make.Now.AddSeconds(30)).Should().Be(ELoginChallengeVerification.Verified);

        var again = () => challenge.Verify("123456", Make.Browser, Make.Now.AddSeconds(31));
        again.Should().Throw<LoginChallengeExpiredException>();
    }

    [Fact]
    public void the_fifth_wrong_code_locks_the_challenge()
    {
        var challenge = OpenForUserWithFinalPassword();
        challenge.SendCode(OtpCode.Of("123456"), Make.Browser, Make.Now);

        for (var i = 1; i < LoginChallenge.MaxFails; i++)
            challenge.Verify("000000", Make.Browser, Make.Now).Should().Be(ELoginChallengeVerification.Wrong);

        challenge.Verify("000000", Make.Browser, Make.Now).Should().Be(ELoginChallengeVerification.Locked);
    }

    [Fact]
    public void a_late_code_is_wrong()
    {
        var challenge = OpenForUserWithFinalPassword();
        challenge.SendCode(OtpCode.Of("123456"), Make.Browser, Make.Now);

        challenge.Verify("123456", Make.Browser, Make.Now.Add(LoginChallenge.CodeLifetime))
            .Should().Be(ELoginChallengeVerification.Wrong);
    }

    [Fact]
    public void another_device_cannot_use_the_challenge()
    {
        var challenge = OpenForUserWithFinalPassword();
        challenge.SendCode(OtpCode.Of("123456"), Make.Browser, Make.Now);

        var act = () => challenge.Verify("123456", Make.OtherBrowser, Make.Now);

        act.Should().Throw<LoginChallengeExpiredException>();
    }

    [Fact]
    public void a_resend_waits_sixty_seconds()
    {
        var challenge = OpenForUserWithFinalPassword();
        challenge.SendCode(OtpCode.Of("123456"), Make.Browser, Make.Now);

        var tooSoon = () => challenge.SendCode(OtpCode.Of("654321"), Make.Browser, Make.Now.AddSeconds(20));
        tooSoon.Should().Throw<OtpResendTooSoonException>();

        challenge.SendCode(OtpCode.Of("654321"), Make.Browser, Make.Now.AddSeconds(60));
        challenge.Verify("654321", Make.Browser, Make.Now.AddSeconds(61)).Should().Be(ELoginChallengeVerification.Verified);
    }
}
