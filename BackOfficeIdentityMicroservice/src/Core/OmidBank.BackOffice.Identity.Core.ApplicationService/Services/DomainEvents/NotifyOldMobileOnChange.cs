using MediatR;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.PanelUsers;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Events;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.Common.Domain;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.DomainEvents;

/// <summary>
/// After the new mobile is saved, sends a notice SMS to the OLD number (the text carries only the last 4 digits of the
/// new one and no user name). A failed SMS never undoes the change: it is recorded as a <see cref="ESecurityEventType.MobileChanged"/>
/// event with success=false and the reason «notice sms failed».
/// </summary>
public sealed class NotifyOldMobileOnChange(
    IPanelUsersCommandRepository users,
    ISmsSender sms,
    ISecurityEventLog securityLog,
    IOptions<PanelUserOptions> options) : INotificationHandler<DomainEventNotification<MobileChanged>>
{
    public const string FailureReason = "notice sms failed";

    public async Task Handle(DomainEventNotification<MobileChanged> notification, CancellationToken ct)
    {
        var changed = notification.Event;
        var user = await users.RetrieveAsync(changed.PanelUserId, ct);
        if (user is null)
            return;

        var message = string.Format(options.Value.MobileChangedTemplate, MobileMask.LastDigits(user.Mobile.Value));
        var sent = false;
        try
        {
            sent = await sms.SendNoticeAsync(changed.OldMobile, message, ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // The change is already saved; the failure is recorded below.
        }

        if (!sent)
            await securityLog.WriteNowAsync(ESecurityEventType.MobileChanged, false, user.Id, user.UserName.Value,
                FailureReason, ct);
    }
}
