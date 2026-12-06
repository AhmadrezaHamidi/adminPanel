using Microsoft.Extensions.Logging.Abstractions;
using OmidBank.AdminPanel.Core.ApplicationService.Services.SecurityEvents;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Domain.SecurityEvents;
using OmidBank.Common.Data.Abstraction;

namespace OmidBank.AdminPanel.UnitTest.ApplicationService;

/// <summary>Adapter: SecurityEventLog builds one event and hands the same event to every sink, in order.</summary>
public class SecurityEventLogSinkTests
{
    private readonly List<string> _calls = [];

    [Fact]
    public async Task every_sink_gets_the_same_event_in_registration_order()
    {
        var log = new RecordingSink("log", _calls);
        var database = new RecordingSink("database", _calls);
        var sut = Create(log, database);

        await sut.AddAsync(ESecurityEventType.LoginFailed, false, null, "ab***(9)", "wrong password", CancellationToken.None);

        _calls.Should().Equal("log", "database");
        log.Received.Should().BeSameAs(database.Received);
        log.Received!.Reason.Should().Be("wrong password");
    }

    [Fact]
    public async Task write_now_never_throws_when_a_sink_fails()
    {
        var sut = Create(new RecordingSink("log", _calls), new FailingSink());

        var act = () => sut.WriteNowAsync(ESecurityEventType.LoginFailed, false, null, null, null, CancellationToken.None);

        await act.Should().NotThrowAsync();
        _calls.Should().Equal("log");
    }

    private static SecurityEventLog Create(params ISecurityEventSink[] sinks) =>
        new(sinks, Substitute.For<IRequestContext>(), Substitute.For<IUnitOfWork>(), TimeProvider.System,
            NullLogger<SecurityEventLog>.Instance);

    private sealed class RecordingSink(string name, List<string> calls) : ISecurityEventSink
    {
        public SecurityEvent? Received { get; private set; }

        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken ct)
        {
            calls.Add(name);
            Received = securityEvent;
            return Task.CompletedTask;
        }
    }

    private sealed class FailingSink : ISecurityEventSink
    {
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken ct) =>
            throw new InvalidOperationException("database down");
    }
}
