using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Authentication;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;
using OmidBank.BackOffice.Identity.Core.Domain.LoginThrottles;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>
/// Domain fix 12 (pentest LOG-04): a typed user name that matches no user can be a password typed in the wrong field,
/// so LoginFailed and UserLocked store it masked; a known user is logged by its real user name.
/// </summary>
public class LoginFailedUserNameMaskingTests
{
    private readonly AuthenticationHarness _harness = new();

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("a", "***(1)")]
    [InlineData("ab", "***(2)")]
    [InlineData("abc", "ab***(3)")]
    [InlineData("abcdefghi", "ab***(9)")]
    [InlineData("  abcdefghi  ", "ab***(9)")]
    [InlineData("مهسا۱۲۳۴", "مه***(8)")]
    public void an_unknown_user_name_is_masked(string? typed, string? logged) =>
        AuthenticationService.MaskUnknownUserName(typed).Should().Be(logged);

    [Fact]
    public void the_mask_never_shows_more_than_two_characters()
    {
        const string password = "MyS3cretPass!";

        var masked = AuthenticationService.MaskUnknownUserName(password)!;

        masked.Should().Be("My***(13)");
        masked.Should().NotContain("S3cret");
    }

    [Fact]
    public async Task a_failed_login_with_an_unknown_name_logs_the_masked_name()
    {
        const string typed = "MyS3cretPass!";
        _harness.Users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((PanelUser?)null);

        await _harness.Service.Login(LoginRequest(typed, "anything-1"), CancellationToken.None);

        await _harness.SecurityLog.Received(1).AddAsync(Arg.Is(ESecurityEventType.LoginFailed), Arg.Is(false),
            Arg.Is<Guid?>(id => id == null), Arg.Is<string?>("My***(13)"), Arg.Any<string?>(), Arg.Any<CancellationToken>());
        await _harness.SecurityLog.DidNotReceive().AddAsync(Arg.Any<ESecurityEventType>(), Arg.Any<bool>(),
            Arg.Any<Guid?>(), Arg.Is<string?>(typed), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task a_failed_login_of_a_known_user_logs_the_stored_user_name()
    {
        var user = Make.User();
        _harness.Users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(user);

        await _harness.Service.Login(LoginRequest("  M.Karimi ", "wrong-1234"), CancellationToken.None);

        await _harness.SecurityLog.Received(1).AddAsync(ESecurityEventType.LoginFailed, false, user.BusinessId,
            user.UserName.Value, "wrong password", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task the_lock_of_an_unknown_name_logs_the_masked_name()
    {
        var throttle = LoginThrottle.Start(LoginThrottle.Normalize("MyS3cretPass!"), Make.Now);
        for (var i = 1; i < LoginThrottle.LockThreshold; i++)
            throttle.RecordFailure(Make.Now);
        _harness.Throttles.RetrieveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(throttle);
        _harness.Users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((PanelUser?)null);

        await _harness.Service.Login(LoginRequest("MyS3cretPass!", "anything-1"), CancellationToken.None);

        await _harness.SecurityLog.Received(1).AddAsync(Arg.Is(ESecurityEventType.UserLocked), Arg.Is(false),
            Arg.Is<Guid?>(id => id == null), Arg.Is<string?>("My***(13)"), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task the_lock_of_a_known_user_logs_the_stored_user_name()
    {
        var user = Make.User();
        var throttle = LoginThrottle.Start(LoginThrottle.Normalize("m.karimi"), Make.Now);
        for (var i = 1; i < LoginThrottle.LockThreshold; i++)
            throttle.RecordFailure(Make.Now);
        _harness.Throttles.RetrieveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(throttle);
        _harness.Users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(user);

        await _harness.Service.Login(LoginRequest("M.KARIMI", "wrong-1234"), CancellationToken.None);

        await _harness.SecurityLog.Received(1).AddAsync(ESecurityEventType.UserLocked, false, user.BusinessId,
            user.UserName.Value, $"{LoginThrottle.LockThreshold} wrong passwords", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task the_throttle_row_of_an_unknown_name_stores_only_the_hash()
    {
        const string typed = "MyS3cretPass!";
        _harness.Users.RetrieveByUserNameAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((PanelUser?)null);
        _harness.Throttles.RetrieveAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((LoginThrottle?)null);

        await _harness.Service.Login(LoginRequest(typed, "anything-1"), CancellationToken.None);

        await _harness.Throttles.Received(1).RetrieveAsync(LoginThrottle.Normalize(typed), Arg.Any<CancellationToken>());
        await _harness.Throttles.Received(1).InsertAsync(
            Arg.Is<LoginThrottle>(throttle => throttle.UserName == LoginThrottle.Normalize(typed)
                                              && !throttle.UserName.Contains("S3cret", StringComparison.OrdinalIgnoreCase)),
            Arg.Any<CancellationToken>());
    }

    private static LoginRequest LoginRequest(string userName, string password) => new()
    {
        UserName = userName,
        Password = password,
        CaptchaToken = Guid.NewGuid(),
        CaptchaValue = "12345"
    };
}
