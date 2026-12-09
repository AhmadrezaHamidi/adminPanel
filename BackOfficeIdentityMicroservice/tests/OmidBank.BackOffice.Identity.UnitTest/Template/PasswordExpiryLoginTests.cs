using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>Template: Password:MaxAgeDays; an expired password turns the login into the change-password step.</summary>
public class PasswordExpiryLoginTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void no_max_age_means_no_expiry(int? days)
    {
        var user = Make.User();
        user.ReplaceTemporaryPassword(PlainPassword.Of("Fresh12345"), Make.Hasher, Make.Now);

        user.RequirePasswordChangeIfExpired(new PasswordOptions { MaxAgeDays = days }.ToPolicy(), Make.Now.AddYears(5))
            .Should().BeFalse();
    }

    [Fact]
    public void an_expired_password_sends_the_login_to_the_change_password_step()
    {
        var user = Make.User();
        user.ReplaceTemporaryPassword(PlainPassword.Of("Fresh12345"), Make.Hasher, Make.Now);
        var policy = new PasswordOptions { MaxAgeDays = 90 }.ToPolicy();

        user.RequirePasswordChangeIfExpired(policy, Make.Now.AddDays(89)).Should().BeFalse();
        user.RequirePasswordChangeIfExpired(policy, Make.Now.AddDays(90)).Should().BeTrue();

        var challenge = LoginChallenge.Open(user, Make.Browser, Make.Now.AddDays(90));
        challenge.RequiresPasswordChange.Should().BeTrue("the new password comes after the code");
    }
}
