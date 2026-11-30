using Microsoft.Extensions.Options;
using NSubstitute.ExceptionExtensions;
using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.ApplicationService.Services.Authentication;
using OmidBank.AdminPanel.Core.ApplicationService.Services.PanelSessions;
using OmidBank.AdminPanel.Core.Contracts.DAL;
using OmidBank.AdminPanel.Core.Contracts.DAL.LoginChallenges;
using OmidBank.AdminPanel.Core.Contracts.DAL.LoginThrottles;
using OmidBank.AdminPanel.Core.Contracts.DAL.PanelSessions;
using OmidBank.AdminPanel.Core.Contracts.DAL.PanelUsers;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Options;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Domain.LoginChallenges;
using OmidBank.AdminPanel.Core.Domain.LoginThrottles;
using OmidBank.AdminPanel.Core.Domain.PanelSessions;
using OmidBank.AdminPanel.Core.Domain.PanelUsers;
using OmidBank.AdminPanel.Core.DomainService.PanelSessions;
using OmidBank.AdminPanel.Resource.Globals.Errors;
using OmidBank.AdminPanel.UnitTest.TestData;

namespace OmidBank.AdminPanel.UnitTest.ApplicationService;

/// <summary>
/// Domain fix 1: when another request saved the same challenge, throttle or user first (RowVersion), or stored the
/// same throttle row first (unique key), login answers with a Conflict result instead of a 500, and a right and a
/// wrong code look the same.
/// </summary>
public class AuthenticationConcurrencyTests
{
    private const string RightCode = "123456";

    private readonly IPanelUsersCommandRepository _users = Substitute.For<IPanelUsersCommandRepository>();
    private readonly ILoginThrottlesCommandRepository _throttles = Substitute.For<ILoginThrottlesCommandRepository>();
    private readonly ILoginChallengesCommandRepository _challenges = Substitute.For<ILoginChallengesCommandRepository>();
    private readonly IPanelSessionsCommandRepository _sessions = Substitute.For<IPanelSessionsCommandRepository>();
    private readonly ICaptchaValidator _captcha = Substitute.For<ICaptchaValidator>();
    private readonly ISmsSender _sms = Substitute.For<ISmsSender>();
    private readonly IOtpCodeGenerator _otpCodes = Substitute.For<IOtpCodeGenerator>();
    private readonly IAccessTokenIssuer _tokenIssuer = Substitute.For<IAccessTokenIssuer>();
    private readonly ISecurityEventLog _securityLog = Substitute.For<ISecurityEventLog>();
    private readonly IRequestContext _requestContext = Substitute.For<IRequestContext>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly AuthenticationService _service;

    public AuthenticationConcurrencyTests()
    {
        _requestContext.UserAgent.Returns("Mozilla/5.0 Chrome/131");
        _captcha.ValidateAsync(Arg.Any<Guid>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(true);
        _sms.SendLoginCodeAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);
        _otpCodes.Next().Returns(OtpCode.Of(RightCode));
        _sessions.RetrieveActiveAsync(Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<PanelSession>());
        _tokenIssuer.Issue(Arg.Any<PanelUser>(), Arg.Any<TimeSpan>(), Arg.Any<DateTime>())
            .Returns(new IssuedToken("token-value", Make.Now.AddHours(24)));

        var policy = new PanelSessionPolicy();
        _service = new AuthenticationService(
            _users, _throttles, _challenges, _sessions, policy, new PanelSessionRevoker(_sessions, policy, _securityLog),
            _captcha, _sms, _otpCodes,
            _tokenIssuer, Make.Hasher, _securityLog, _requestContext, Options.Create(new LoginOptions()), _unitOfWork,
            new FixedTimeProvider(Make.Now));
    }

    // ── VerifyOtp ────────────────────────────────────────────────────────────

    [Fact]
    public async Task a_wrong_code_that_loses_the_race_gets_a_conflict_not_an_exception()
    {
        var challenge = ChallengeWithCodeSent();
        SaveFailsWith(new ConcurrencyConflictException());

        var result = await _service.VerifyOtp(OtpRequest(challenge, "000000"), CancellationToken.None);

        ShouldBeConflict(result);
    }

    [Fact]
    public async Task a_right_code_that_loses_the_race_gets_a_conflict_and_no_token()
    {
        var challenge = ChallengeWithCodeSent();
        SaveFailsWith(new ConcurrencyConflictException());

        var result = await _service.VerifyOtp(OtpRequest(challenge, RightCode), CancellationToken.None);

        ShouldBeConflict(result);
        result.Data.Should().BeNull("a token must not leave the service when the session was not saved");
    }

    [Fact]
    public async Task a_right_and_a_wrong_code_fail_the_same_way_on_a_conflict()
    {
        SaveFailsWith(new ConcurrencyConflictException());

        var right = await _service.VerifyOtp(OtpRequest(ChallengeWithCodeSent(), RightCode), CancellationToken.None);
        var wrong = await _service.VerifyOtp(OtpRequest(ChallengeWithCodeSent(), "000000"), CancellationToken.None);

        right.IsSuccess.Should().Be(wrong.IsSuccess);
        right.Error!.Category.Should().Be(wrong.Error!.Category);
        right.Error.Code.Should().Be(wrong.Error.Code);
        right.Error.Message.Should().Be(wrong.Error.Message);
    }

    [Fact]
    public async Task a_locking_wrong_code_that_loses_the_race_gets_a_conflict()
    {
        var challenge = ChallengeWithCodeSent();
        for (var i = 1; i < LoginChallenge.MaxFails; i++)
            challenge.Verify("000000", Make.Browser, Make.Now);
        SaveFailsWith(new ConcurrencyConflictException());

        var result = await _service.VerifyOtp(OtpRequest(challenge, "000000"), CancellationToken.None);

        ShouldBeConflict(result);
    }

    [Fact]
    public async Task a_wrong_code_without_a_race_is_still_reported_as_wrong()
    {
        var challenge = ChallengeWithCodeSent();

        var result = await _service.VerifyOtp(OtpRequest(challenge, "000000"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be(AdminPanelErrorCodes.OtpWrong);
    }

    [Fact]
    public async Task a_right_code_without_a_race_gives_a_token()
    {
        var challenge = ChallengeWithCodeSent();

        var result = await _service.VerifyOtp(OtpRequest(challenge, RightCode), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Token.Should().Be("token-value");
    }

    // ── Login ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task a_wrong_password_that_loses_the_race_on_the_throttle_gets_a_conflict()
    {
        _users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(UserWithFinalPassword());
        _throttles.RetrieveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(LoginThrottle.Start("m.karimi", Make.Now));
        SaveFailsWith(new ConcurrencyConflictException());

        var result = await _service.Login(LoginRequest("wrong-1234"), CancellationToken.None);

        ShouldBeConflict(result);
    }

    [Fact]
    public async Task two_first_failures_for_one_name_race_on_the_unique_key_and_get_a_conflict()
    {
        _users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(UserWithFinalPassword());
        _throttles.RetrieveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((LoginThrottle?)null);
        SaveFailsWith(new DuplicateRecordException());

        var result = await _service.Login(LoginRequest("wrong-1234"), CancellationToken.None);

        ShouldBeConflict(result);
        await _throttles.Received(1).InsertAsync(Arg.Any<LoginThrottle>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task a_right_password_that_loses_the_race_gets_a_conflict_and_no_tracker()
    {
        _users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(UserWithFinalPassword());
        SaveFailsWith(new ConcurrencyConflictException());

        var result = await _service.Login(LoginRequest("NewPass123"), CancellationToken.None);

        ShouldBeConflict(result);
        result.Data.Should().BeNull();
    }

    [Fact]
    public async Task a_save_error_that_is_not_a_conflict_is_not_hidden()
    {
        var challenge = ChallengeWithCodeSent();
        SaveFailsWith(new InvalidOperationException("database is down"));

        var act = () => _service.VerifyOtp(OtpRequest(challenge, "000000"), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    // ── helpers ──────────────────────────────────────────────────────────────

    private static PanelUser UserWithFinalPassword()
    {
        var user = Make.User();
        user.ReplaceTemporaryPassword(PlainPassword.Of("NewPass123"), Make.Hasher, Make.Now);
        return user;
    }

    /// <summary>A challenge with code <see cref="RightCode"/> sent, its user known to the user repository.</summary>
    private LoginChallenge ChallengeWithCodeSent()
    {
        var user = UserWithFinalPassword();
        var challenge = LoginChallenge.Open(user, Make.Browser, Make.Now);
        challenge.SendCode(OtpCode.Of(RightCode), Make.Browser, Make.Now);

        _users.RetrieveAsync(user.BusinessId, Arg.Any<CancellationToken>()).Returns(user);
        _challenges.RetrieveAsync(challenge.BusinessId, Arg.Any<CancellationToken>()).Returns(challenge);
        return challenge;
    }

    private void SaveFailsWith(Exception exception) =>
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>()).ThrowsAsync(exception);

    private static LoginOtpRequest OtpRequest(LoginChallenge challenge, string code) =>
        new() { OtpTracker = challenge.BusinessId, Code = code };

    private static LoginRequest LoginRequest(string password) => new()
    {
        UserName = "m.karimi",
        Password = password,
        CaptchaToken = Guid.NewGuid(),
        CaptchaValue = "12345"
    };

    private static void ShouldBeConflict(Result<LoginResponse> result)
    {
        result.IsSuccess.Should().BeFalse();
        result.Error!.Category.Should().Be(EErrorCategory.Business);
        result.Error.Code.Should().Be(AdminPanelErrorCodes.ConcurrencyConflict);
        result.Error.Message.Should().Be(AdminPanelErrorMessages.ConcurrencyConflict);
    }
}
