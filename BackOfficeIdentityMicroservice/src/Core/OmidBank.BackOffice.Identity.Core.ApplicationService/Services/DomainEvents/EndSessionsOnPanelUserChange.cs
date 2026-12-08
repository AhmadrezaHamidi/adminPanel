using MediatR;
using OmidBank.Common.Data.Abstraction;
using OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Events;
using OmidBank.Common.Domain;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.DomainEvents;

/// <summary>
/// Ends the user's sessions after a change that alters the user's access. The services still call
/// <see cref="IPanelSessionRevoker"/> directly (kept for a small change), so usually nothing is left to end here;
/// this handler is the safety net for any new path that forgets it.
/// </summary>
public sealed class EndSessionsOnPanelUserChange(
    IPanelUsersCommandRepository users,
    IPanelSessionRevoker sessionRevoker,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) :
    INotificationHandler<DomainEventNotification<PanelUserDeactivated>>,
    INotificationHandler<DomainEventNotification<PanelUserSuspended>>,
    INotificationHandler<DomainEventNotification<PanelUserLocked>>,
    INotificationHandler<DomainEventNotification<PasswordChanged>>,
    INotificationHandler<DomainEventNotification<RolesChanged>>
{
    public Task Handle(DomainEventNotification<PanelUserDeactivated> notification, CancellationToken ct) =>
        EndAsync(notification.Event, ESessionEndReason.UserDeactivated, ct);

    public Task Handle(DomainEventNotification<PanelUserSuspended> notification, CancellationToken ct) =>
        EndAsync(notification.Event, ESessionEndReason.UserDeactivated, ct);

    public Task Handle(DomainEventNotification<PanelUserLocked> notification, CancellationToken ct) =>
        EndAsync(notification.Event, ESessionEndReason.UserDeactivated, ct);

    public Task Handle(DomainEventNotification<PasswordChanged> notification, CancellationToken ct) =>
        EndAsync(notification.Event, ESessionEndReason.PasswordChanged, ct);

    public Task Handle(DomainEventNotification<RolesChanged> notification, CancellationToken ct) =>
        EndAsync(notification.Event, ESessionEndReason.AccessChanged, ct);

    private async Task EndAsync(PanelUserEvent domainEvent, ESessionEndReason reason, CancellationToken ct)
    {
        var user = await users.RetrieveAsync(domainEvent.PanelUserId, ct);
        if (user is null)
            return;

        if (await sessionRevoker.EndAllAsync(user, reason, timeProvider.GetLocalNow().DateTime, ct) > 0)
            await unitOfWork.SaveChangesAsync(ct);
    }
}
