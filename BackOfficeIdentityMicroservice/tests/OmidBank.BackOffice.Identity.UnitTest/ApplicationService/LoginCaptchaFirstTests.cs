using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>QA AUT-77: without a solved captcha the login does not read the throttle, so it never says "throttled".</summary>
public class LoginCaptchaFirstTests
{
    private readonly AuthenticationHarness _harness = new();

    [Fact]
    public async Task a_wrong_captcha_answers_captcha_invalid_before_the_throttle_is_read()
    {
        _harness.Captcha.ValidateAsync(Arg.Any<Guid>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(false);

        var result = await _harness.Service.Login(new LoginRequest
        {
            UserName = "m.karimi", Password = "anything", CaptchaToken = Guid.NewGuid(), CaptchaValue = "00000"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be(BackOfficeIdentityErrorCodes.CaptchaInvalid);
        await _harness.Throttles.DidNotReceiveWithAnyArgs().RetrieveAsync(default!, default);
        await _harness.Users.DidNotReceiveWithAnyArgs().RetrieveByUserNameAsync(default!, default);
    }
}
