using System.Net;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;
using OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Authentication;

/// <summary>
/// Per-user SMS code limits (defaults: 10 wrong codes in 60 min lock 30 min; 10 login SMS per day), counted across
/// challenges, reset only by a full login, the lock written to the security event log.
/// </summary>
public class OtpPerUserLimitTests(BackOfficeIdentityApiFactory factory) : ApiTest(factory)
{
    private const int MaxWrongCodes = 10;
    private const int MaxSmsPerDay = 10;

    [Fact]
    public async Task Ten_wrong_codes_across_challenges_lock_the_user_even_with_the_right_password()
    {
        var user = await SignedInUserAsync();

        ApiResponse<Core.Contracts.Services.Authentication.Response.LoginResponse> last = null!;
        for (var challenge = 0; challenge < MaxWrongCodes / LoginChallenge.MaxFails; challenge++)
        {
            var client = Anonymous();
            var tracker = (await Auth.LoginAsync(client, user.UserName, TestData.Password)).ShouldSucceed().OtpTracker!.Value;
            for (var i = 0; i < LoginChallenge.MaxFails; i++)
                last = await Auth.VerifyOtpAsync(client, tracker, "000000");
        }

        last.ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.OtpUserLocked);
        last.Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromMinutes(30));

        var again = await Auth.LoginAsync(Anonymous(), user.UserName, TestData.Password);
        again.ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.OtpUserLocked);
        again.Headers.RetryAfter.Should().NotBeNull();

        var locks = await SecurityEventsAsync(ESecurityEventType.OtpLocked, user.Id);
        locks.Should().ContainSingle();
        locks[0].UserName.Should().NotBe(user.UserName).And.EndWith($"({user.UserName.Length})");
    }

    [Fact]
    public async Task The_eleventh_login_sms_of_the_day_is_refused()
    {
        var user = await SignedInUserAsync();
        for (var i = 0; i < MaxSmsPerDay; i++)
            (await Auth.LoginAsync(Anonymous(), user.UserName, TestData.Password)).ShouldSucceed();

        var refused = await Auth.LoginAsync(Anonymous(), user.UserName, TestData.Password);

        refused.ShouldFail(HttpStatusCode.BadRequest, BackOfficeIdentityErrorCodes.OtpDailySmsLimit);
        refused.Headers.RetryAfter!.Delta.Should().BePositive();
        (await SecurityEventsAsync(ESecurityEventType.OtpLocked, user.Id)).Should().ContainSingle();
    }

    [Fact]
    public async Task A_full_login_resets_the_counts_and_the_right_password_does_not()
    {
        var user = await SignedInUserAsync();
        await WrongCodesAsync(user.UserName, LoginChallenge.MaxFails);      // 5
        await WrongCodesAsync(user.UserName, LoginChallenge.MaxFails - 1);  // 9: the right password did not reset

        var client = Anonymous();
        var tracker = (await Auth.LoginAsync(client, user.UserName, TestData.Password)).ShouldSucceed().OtpTracker!.Value;
        (await Auth.VerifyOtpAsync(client, tracker)).ShouldSucceed();       // full login: back to 0

        await WrongCodesAsync(user.UserName, LoginChallenge.MaxFails);
        await WrongCodesAsync(user.UserName, LoginChallenge.MaxFails - 1);  // 9 again, no lock
        (await Auth.LoginAsync(Anonymous(), user.UserName, TestData.Password)).ShouldSucceed();
        (await SecurityEventsAsync(ESecurityEventType.OtpLocked, user.Id)).Should().BeEmpty();
    }

    private async Task<Core.Contracts.Services.PanelUsers.Response.PanelUserResponse> SignedInUserAsync() =>
        (await Given.SignedInUserAsync(PanelPermissionKeys.UsersRead)).User;

    /// <summary>One new challenge with <paramref name="count"/> wrong codes.</summary>
    private async Task WrongCodesAsync(string userName, int count)
    {
        var client = Anonymous();
        var tracker = (await Auth.LoginAsync(client, userName, TestData.Password)).ShouldSucceed().OtpTracker!.Value;
        for (var i = 0; i < count; i++)
            await Auth.VerifyOtpAsync(client, tracker, "000000");
    }
}
