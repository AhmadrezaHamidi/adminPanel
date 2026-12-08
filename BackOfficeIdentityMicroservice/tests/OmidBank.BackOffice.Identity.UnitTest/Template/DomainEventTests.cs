using Microsoft.EntityFrameworkCore;
using NSubstitute;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Events;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Entities.SecurityEvents;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Persistence;
using OmidBank.BackOffice.Identity.UnitTest.TestData;
using OmidBank.Common.Domain;

namespace OmidBank.BackOffice.Identity.UnitTest.Template;

/// <summary>Template: domain events are raised by the aggregate and published only after a successful save.</summary>
public class DomainEventTests
{
    [Fact]
    public void status_changes_raise_one_event_each_and_a_repeat_raises_none()
    {
        var user = Make.User();

        user.Suspend(Make.Now);
        user.Suspend(Make.Now);
        user.Lock(Make.Now);
        user.Deactivate(Make.Now);

        user.DomainEvents.Select(e => e.GetType()).Should()
            .Equal(typeof(PanelUserSuspended), typeof(PanelUserLocked), typeof(PanelUserDeactivated));
        user.DomainEvents.Cast<PanelUserEvent>().Should().OnlyContain(e => e.PanelUserId == user.BusinessId);
    }

    [Fact]
    public void password_and_role_changes_raise_events_and_clear_empties_the_list()
    {
        var user = Make.User();

        user.ResetPassword(PlainPassword.Of("NewPass123"), Make.Hasher, Make.Now);
        user.AssignRoles([Make.RoleOf(ERoleScope.Global)], null, Make.Now);

        user.DomainEvents.Select(e => e.GetType()).Should().Equal(typeof(PasswordChanged), typeof(RolesChanged));

        user.ClearDomainEvents();
        user.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void the_tracker_hands_out_each_event_once()
    {
        var tracker = new AggregateTracker();
        var user = Make.User();
        user.Deactivate(Make.Now);
        tracker.Track(user);
        tracker.Track(user);

        tracker.TakeEvents().Should().ContainSingle().Which.Should().BeOfType<PanelUserDeactivated>();
        tracker.TakeEvents().Should().BeEmpty();
        user.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public async Task events_are_published_after_a_successful_save()
    {
        var (unitOfWork, _, tracker, dispatcher) = Build();
        var user = Make.User();
        user.Deactivate(Make.Now);
        tracker.Track(user);

        await unitOfWork.SaveChangesAsync();

        await dispatcher.Received(1).DispatchAsync(
            Arg.Is<IReadOnlyList<IDomainEvent>>(events => events.Count == 1 && events[0] is PanelUserDeactivated),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task nothing_is_published_when_the_save_fails()
    {
        var (unitOfWork, dbContext, tracker, dispatcher) = Build();
        var user = Make.User();
        user.Deactivate(Make.Now);
        tracker.Track(user);
        // The append-only guard refuses a changed security event, so SaveChanges throws.
        dbContext.Entry(new SecurityEventEntity { Id = 1, BusinessId = Guid.NewGuid() }).State = EntityState.Modified;

        var act = () => unitOfWork.SaveChangesAsync();

        await act.Should().ThrowAsync<InvalidOperationException>();
        await dispatcher.DidNotReceiveWithAnyArgs().DispatchAsync(default!, default);
        user.DomainEvents.Should().ContainSingle("the events wait for a save that succeeds");
    }

    private static (EfCoreUnitOfWork, AppDbContext, AggregateTracker, IDomainEventDispatcher) Build()
    {
        var dbContext = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        var tracker = new AggregateTracker();
        var dispatcher = Substitute.For<IDomainEventDispatcher>();
        return (new EfCoreUnitOfWork(dbContext, tracker, dispatcher), dbContext, tracker, dispatcher);
    }
}
