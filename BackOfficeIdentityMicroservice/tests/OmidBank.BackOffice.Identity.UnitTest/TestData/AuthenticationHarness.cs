using OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;
using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Authentication;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.LoginThrottles;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.OtpThrottles;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Models;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.LoginChallenges;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.DomainService.PanelSessions;

namespace OmidBank.BackOffice.Identity.UnitTest.TestData;

/// <summary>
/// <see cref="AuthenticationService"/> with substitutes: captcha and SMS succeed, every code is <see cref="RightCode"/>,
/// the request comes from <see cref="Make.Browser"/>, no session is open, and the clock reads <see cref="Make.Now"/>.
/// Real <see cref="PanelSessionPolicy"/>, <see cref="PanelSessionRevoker"/> and <see cref="FakePasswordHasher"/>.
/// </summary>
internal sealed class AuthenticationHarness
{
    public const string RightCode = "123456";

    public IPanelUsersCommandRepository Users { get; } = Substitute.For<IPanelUsersCommandRepository>();
    public ILoginThrottlesCommandRepository Throttles { get; } = Substitute.For<ILoginThrottlesCommandRepository>();
    public IOtpThrottlesCommandRepository OtpThrottles { get; } = Substitute.For<IOtpThrottlesCommandRepository>();
    public LoginOptions LoginOptions { get; } = new();
    public ILoginChallengesCommandRepository Challenges { get; } = Substitute.For<ILoginChallengesCommandRepository>();
    public IPanelSessionsCommandRepository Sessions { get; } = Substitute.For<IPanelSessionsCommandRepository>();
    public ICaptchaValidator Captcha { get; } = Substitute.For<ICaptchaValidator>();
    public ILoginSprayGuard SprayGuard { get; } = Substitute.For<ILoginSprayGuard>();
    public ISmsSender Sms { get; } = Substitute.For<ISmsSender>();
    public IUserNotifier Notifier { get; } = Substitute.For<IUserNotifier>();
    public IOtpCodeGenerator OtpCodes { get; } = Substitute.For<IOtpCodeGenerator>();
    public ISessionIdIssuer SessionIds { get; } = Substitute.For<ISessionIdIssuer>();
    public ISecurityEventLog SecurityLog { get; } = Substitute.For<ISecurityEventLog>();
    public IRequestContext RequestContext { get; } = Substitute.For<IRequestContext>();
    public IUnitOfWork UnitOfWork { get; } = Substitute.For<IUnitOfWork>();
    public AuthenticationService Service { get; }

    public AuthenticationHarness()
    {
        RequestContext.UserAgent.Returns("Mozilla/5.0 Chrome/131");
        Captcha.ValidateAsync(Arg.Any<Guid>(), Arg.Any<string?>(), Arg.Any<CancellationToken>()).Returns(true);
        Sms.SendLoginCodeAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(true);
        OtpCodes.Next().Returns(OtpCode.Of(RightCode));
        Sessions.RetrieveActiveAsync(Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<CancellationToken>())
            .Returns(Array.Empty<PanelSession>());
        SessionIds.Issue(Arg.Any<TimeSpan>(), Arg.Any<DateTime>())
            .Returns(new IssuedSession("session-id-value", Make.Now.AddHours(24)));
        SessionIds.IsWellFormed(Arg.Any<string?>()).Returns(call => !string.IsNullOrEmpty(call.Arg<string?>()));

        var policy = new PanelSessionPolicy();
        Service = new AuthenticationService(
            Users, Throttles, Challenges, Sessions, policy, new PanelSessionRevoker(Sessions, policy, SecurityLog),
            Captcha, SprayGuard, Sms, OtpCodes, SessionIds, Make.Hasher, SecurityLog, RequestContext,
            Options.Create(LoginOptions), UnitOfWork, new FixedTimeProvider(Make.Now),
            Options.Create(new PasswordOptions()), OtpThrottles, Notifier);
    }
}
