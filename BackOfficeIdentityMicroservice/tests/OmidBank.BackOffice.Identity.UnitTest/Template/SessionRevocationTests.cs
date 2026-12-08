using Microsoft.EntityFrameworkCore;
using NSubstitute;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.DomainEvents;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelSessions.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.PanelSessions.MappingProfile;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.PanelSessions;
using OmidBank.BackOffice.Identity.UnitTest.TestData;
using OmidBank.Common.Domain;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>بستن نشست بعد از ذخیره منتشر می‌شود تا سرویس‌های دیگر کش توکن را همان لحظه پاک کنند.</summary>
public class SessionRevocationTests
{
    private static PanelSession NewSession(Guid userId) =>
        PanelSession.Start(userId, TokenHash.Of("token-" + Guid.NewGuid()), Make.Browser, "10.0.0.1", TimeSpan.FromHours(1), Make.Now);

    [Fact]
    public void ending_a_session_raises_one_event_and_a_repeat_raises_none()
    {
        var userId = Guid.NewGuid();
        var session = NewSession(userId);

        session.End(ESessionEndReason.LoggedOut, Make.Now).Should().BeTrue();
        session.End(ESessionEndReason.RevokedByAdmin, Make.Now).Should().BeFalse();

        var ended = session.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<PanelSessionEnded>().Subject;
        ended.PanelUserId.Should().Be(userId);
        ended.Reason.Should().Be(ESessionEndReason.LoggedOut);
    }

    [Fact]
    public void starting_a_session_raises_nothing() =>
        NewSession(Guid.NewGuid()).DomainEvents.Should().BeEmpty();

    [Fact]
    public async Task an_ended_session_is_published_only_after_the_save()
    {
        var dbContext = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var session = NewSession(Guid.NewGuid());
        var entity = PanelSessionEntityProfile.ToEntity(session);
        entity.RowVersion = [1]; // SQL Server fills it; the in-memory provider does not.
        dbContext.PanelSession.Add(entity);
        await dbContext.SaveChangesAsync();

        var tracker = new AggregateTracker();
        var dispatcher = Substitute.For<IDomainEventDispatcher>();
        var repository = new PanelSessionsCommandRepository(dbContext, tracker);
        session.End(ESessionEndReason.LoggedOut, Make.Now);
        await repository.UpdateAsync([session]);

        await dispatcher.DidNotReceiveWithAnyArgs().DispatchAsync(default!, default);
        await new EfCoreUnitOfWork(dbContext, tracker, dispatcher).SaveChangesAsync();

        await dispatcher.Received(1).DispatchAsync(
            Arg.Is<IReadOnlyList<IDomainEvent>>(events => events.Count == 1 && events[0] is PanelSessionEnded),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task the_handler_publishes_the_user_id()
    {
        var publisher = Substitute.For<ISessionRevocationPublisher>();
        var userId = Guid.NewGuid();

        await new AnnounceEndedSession(publisher).Handle(
            new DomainEventNotification<PanelSessionEnded>(new PanelSessionEnded(Guid.NewGuid(), userId,
                ESessionEndReason.PasswordChanged, Make.Now)), CancellationToken.None);

        await publisher.Received(1).PublishAsync(userId, Arg.Any<CancellationToken>());
    }
}
