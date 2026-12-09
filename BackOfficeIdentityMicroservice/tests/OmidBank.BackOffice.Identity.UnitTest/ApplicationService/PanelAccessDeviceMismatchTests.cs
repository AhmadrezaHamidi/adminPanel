using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Exceptions;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelAccess;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Permissions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.Roles;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.UnitTest.TestData;

namespace OmidBank.BackOffice.Identity.UnitTest.ApplicationService;

/// <summary>Login review item 10: a session id presented from another device ends the session and logs an event.</summary>
public class PanelAccessDeviceMismatchTests
{
    private const string Token = "session-1";
    private const string UserAgent = "Mozilla/5.0 Chrome/131";

    private readonly ISessionIdIssuer _sessionIds = Substitute.For<ISessionIdIssuer>();
    private readonly IPanelSessionsCommandRepository _sessions = Substitute.For<IPanelSessionsCommandRepository>();
    private readonly IPanelUsersCommandRepository _users = Substitute.For<IPanelUsersCommandRepository>();
    private readonly ISecurityEventLog _securityLog = Substitute.For<ISecurityEventLog>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FixedTimeProvider _clock = new(Make.Now);
    private readonly LoginOptions _options = new() { IdleTimeoutMinutes = 15 };
    private readonly PanelSession _session;
    private readonly PanelAccessService _service;

    public PanelAccessDeviceMismatchTests()
    {
        var userId = Guid.NewGuid();
        _session = PanelSession.Start(userId, TokenHash.Of(Token), Make.Browser, "10.0.0.1", TimeSpan.FromHours(24), Make.Now);
        _sessionIds.IsWellFormed(Token).Returns(true);
        _sessions.RetrieveByTokenAsync(Arg.Any<TokenHash>(), Arg.Any<CancellationToken>()).Returns(_session);

        _service = new PanelAccessService(_sessionIds, _sessions, _users, Substitute.For<IRolesCommandRepository>(),
            Substitute.For<IPermissionsQueryRepository>(), _securityLog, _unitOfWork, Options.Create(_options), _clock,
            NullLogger<PanelAccessService>.Instance);
    }

    [Fact]
    public async Task another_user_agent_ends_the_session_and_logs_an_event()
    {
        var result = await _service.Resolve(Token, "curl/8.0", CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        _session.Status.Should().Be(EPanelSessionStatus.Ended);
        _session.EndReason.Should().Be(ESessionEndReason.DeviceMismatch);
        await _sessions.Received(1).UpdateAsync(Arg.Any<IReadOnlyCollection<PanelSession>>(), Arg.Any<CancellationToken>());
        await _securityLog.Received(1).AddAsync(ESecurityEventType.SessionRevoked, true, _session.PanelUserId, null,
            "DeviceMismatch: User-Agent differs from the login device", Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task the_original_device_is_refused_after_the_session_ended()
    {
        await _service.Resolve(Token, "curl/8.0", CancellationToken.None);
        _securityLog.ClearReceivedCalls();

        var result = await _service.Resolve(Token, UserAgent, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        await _securityLog.DidNotReceiveWithAnyArgs().AddAsync(default, default, default, default, default, default);
    }
}
