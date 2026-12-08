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

/// <summary>Idle timeout in <see cref="PanelAccessService.Resolve"/>: idle sessions end there, with an event.</summary>
public class PanelAccessIdleTimeoutTests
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

    public PanelAccessIdleTimeoutTests()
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
    public async Task an_idle_session_is_refused_ended_and_logged()
    {
        _clock.Now = Make.Now.AddMinutes(15);

        var result = await _service.Resolve(Token, UserAgent, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        _session.EndReason.Should().Be(ESessionEndReason.IdleTimeout);
        await _sessions.Received(1).UpdateAsync(
            Arg.Is<IReadOnlyCollection<PanelSession>>(s => s.Count == 1 && ReferenceEquals(s.First(), _session)),
            Arg.Any<CancellationToken>());
        await _securityLog.Received(1).AddAsync(ESecurityEventType.SessionRevoked, true, _session.PanelUserId, null,
            "IdleTimeout: 1 session(s)", Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _users.DidNotReceive().RetrieveAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task an_active_session_is_not_ended()
    {
        _clock.Now = Make.Now.AddMinutes(14);

        await _service.Resolve(Token, UserAgent, CancellationToken.None);

        _session.IsActiveAt(_clock.Now).Should().BeTrue();
        await _securityLog.DidNotReceiveWithAnyArgs().AddAsync(default, default, default, default, default, default);
    }

    [Fact]
    public async Task zero_idle_timeout_turns_the_check_off()
    {
        _options.IdleTimeoutMinutes = 0;
        _clock.Now = Make.Now.AddHours(23);

        await _service.Resolve(Token, UserAgent, CancellationToken.None);

        _session.IsActiveAt(_clock.Now).Should().BeTrue();
    }

    [Fact]
    public async Task a_parallel_save_conflict_does_not_fail_the_request()
    {
        _clock.Now = Make.Now.AddMinutes(20);
        _unitOfWork.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns<int>(_ => throw new ConcurrencyConflictException(new Exception("row version")));

        var act = () => _service.Resolve(Token, UserAgent, CancellationToken.None);

        await act.Should().NotThrowAsync();
    }
}
