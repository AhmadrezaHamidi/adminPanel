using MediatR;

namespace OmidBank.Common.Domain;

/// <summary>Template: wraps a domain event for MediatR, so the domain needs no MediatR reference.</summary>
public sealed record DomainEventNotification<TEvent>(TEvent Event) : INotification
    where TEvent : IDomainEvent;
