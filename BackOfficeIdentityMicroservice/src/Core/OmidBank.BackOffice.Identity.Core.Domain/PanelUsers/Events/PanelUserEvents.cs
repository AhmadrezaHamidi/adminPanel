using OmidBank.BackOffice.Identity.Core.Domain.Common;

namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Events;

/// <summary>A change to a panel user that ends the user's access as it was (sessions, cached permissions).</summary>
public abstract record PanelUserEvent(Guid PanelUserId, DateTime OccurredAt) : IDomainEvent;

public sealed record PanelUserDeactivated(Guid PanelUserId, DateTime OccurredAt) : PanelUserEvent(PanelUserId, OccurredAt);

public sealed record PanelUserSuspended(Guid PanelUserId, DateTime OccurredAt) : PanelUserEvent(PanelUserId, OccurredAt);

public sealed record PanelUserLocked(Guid PanelUserId, DateTime OccurredAt) : PanelUserEvent(PanelUserId, OccurredAt);

/// <summary>The password changed: by the user, at the first login, or by an admin reset.</summary>
public sealed record PasswordChanged(Guid PanelUserId, DateTime OccurredAt) : PanelUserEvent(PanelUserId, OccurredAt);

/// <summary>The user's roles or groups changed (assign, join, renew, leave).</summary>
public sealed record RolesChanged(Guid PanelUserId, DateTime OccurredAt) : PanelUserEvent(PanelUserId, OccurredAt);

/// <summary>
/// The mobile number changed. <paramref name="OldMobile"/> is the full previous number, kept only so the notice SMS can
/// reach it; the event is never stored or logged as is.
/// </summary>
public sealed record MobileChanged(Guid PanelUserId, DateTime OccurredAt, string OldMobile) : PanelUserEvent(PanelUserId, OccurredAt);
