using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Domain;

/// <summary>Domain fix 4: the wrong-code limit covers the whole challenge; a resend gives no new guesses.</summary>
public class LoginChallengeFailLimitTests
{
    private const string Wrong = "000000";

    private static LoginChallenge OpenWithCode(string code = "123456")
    {
        var user = Make.User();
        user.ReplaceTemporaryPassword(PlainPassword.Of("NewPass123"), Make.Hasher, Make.Now);
        var challenge = LoginChallenge.Open(user, Make.Browser, Make.Now);
        challenge.SendCode(OtpCode.Of(code), Make.Browser, Make.Now);
        return challenge;
    }

    private static DateTime AfterResendWait(int sends) => Make.Now.Add(LoginChallenge.ResendInterval * sends);

    [Fact]
    public void a_resend_does_not_reset_the_wrong_codes()
    {
        var challenge = OpenWithCode();
        for (var i = 1; i < LoginChallenge.MaxFails; i++)
            challenge.Verify(Wrong, Make.Browser, Make.Now);

        challenge.SendCode(OtpCode.Of("654321"), Make.Browser, AfterResendWait(1));

        challenge.Fails.Should().Be(LoginChallenge.MaxFails - 1);
    }

    [Fact]
    public void the_first_wrong_code_after_a_resend_can_lock_the_challenge()
    {
        var challenge = OpenWithCode();
        for (var i = 1; i < LoginChallenge.MaxFails; i++)
            challenge.Verify(Wrong, Make.Browser, Make.Now).Should().Be(ELoginChallengeVerification.Wrong);
        var resentAt = AfterResendWait(1);
        challenge.SendCode(OtpCode.Of("654321"), Make.Browser, resentAt);

        challenge.Verify(Wrong, Make.Browser, resentAt.AddSeconds(1)).Should().Be(ELoginChallengeVerification.Locked);

        var withTheNewCode = () => challenge.Verify("654321", Make.Browser, resentAt.AddSeconds(2));
        withTheNewCode.Should().Throw<LoginChallengeExpiredException>();
    }

    [Fact]
    public void every_send_together_gives_only_max_fails_guesses()
    {
        var challenge = OpenWithCode();
        var guesses = 0;
        var result = ELoginChallengeVerification.Wrong;

        for (var send = 0; send < LoginChallenge.MaxSends && result != ELoginChallengeVerification.Locked; send++)
        {
            var at = AfterResendWait(send);
            if (send > 0)
                challenge.SendCode(OtpCode.Of("123456"), Make.Browser, at);

            for (var i = 0; i < 2 && result != ELoginChallengeVerification.Locked; i++)
            {
                result = challenge.Verify(Wrong, Make.Browser, at.AddSeconds(1));
                guesses++;
            }
        }

        result.Should().Be(ELoginChallengeVerification.Locked);
        guesses.Should().Be(LoginChallenge.MaxFails);
    }

    [Fact]
    public void a_locked_challenge_cannot_send_a_new_code()
    {
        var challenge = OpenWithCode();
        for (var i = 0; i < LoginChallenge.MaxFails; i++)
            challenge.Verify(Wrong, Make.Browser, Make.Now);

        var resend = () => challenge.SendCode(OtpCode.Of("654321"), Make.Browser, AfterResendWait(1));

        resend.Should().Throw<LoginChallengeExpiredException>();
    }

    [Fact]
    public void the_right_new_code_still_works_after_some_wrong_ones()
    {
        var challenge = OpenWithCode();
        for (var i = 1; i < LoginChallenge.MaxFails; i++)
            challenge.Verify(Wrong, Make.Browser, Make.Now);
        var resentAt = AfterResendWait(1);
        challenge.SendCode(OtpCode.Of("654321"), Make.Browser, resentAt);

        challenge.Verify("654321", Make.Browser, resentAt.AddSeconds(1)).Should().Be(ELoginChallengeVerification.Verified);
    }

    [Fact]
    public void the_old_code_is_wrong_after_a_resend_and_counts_as_a_fail()
    {
        var challenge = OpenWithCode("123456");
        var resentAt = AfterResendWait(1);
        challenge.SendCode(OtpCode.Of("654321"), Make.Browser, resentAt);

        challenge.Verify("123456", Make.Browser, resentAt.AddSeconds(1)).Should().Be(ELoginChallengeVerification.Wrong);

        challenge.Fails.Should().Be(1);
    }
}
