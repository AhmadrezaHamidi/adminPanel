using MediatR;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelSessions.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;
using OmidBank.Common.Domain;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.DomainEvents;

/// <summary>
/// بعد از ذخیرهٔ نشست بسته‌شده، شناسهٔ کاربر را منتشر می‌کند. اگر Redis در دسترس نباشد dispatcher خطا را لاگ می‌کند و
/// درخواست کاربر خراب نمی‌شود؛ سرویس‌های دیگر حداکثر بعد از عمر کششان (BackOfficeIdentity:CacheSeconds) متوجه می‌شوند.
/// </summary>
public sealed class AnnounceEndedSession(ISessionRevocationPublisher publisher)
    : INotificationHandler<DomainEventNotification<PanelSessionEnded>>
{
    public Task Handle(DomainEventNotification<PanelSessionEnded> notification, CancellationToken ct) =>
        publisher.PublishAsync(notification.Event.PanelUserId, ct);
}
