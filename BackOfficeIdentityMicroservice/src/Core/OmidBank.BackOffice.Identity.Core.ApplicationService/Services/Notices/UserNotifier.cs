using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Notices;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.Notices;

/// <summary>Called after the change is saved: a failed SMS is only logged, so login and password change never fail because of it.</summary>
public sealed class UserNotifier(
    ISmsSender sms,
    IRequestContext requestContext,
    IOptions<NoticeOptions> options,
    TimeProvider timeProvider,
    ILogger<UserNotifier> logger) : IUserNotifier
{
    public Task LoginAsync(PanelUser user, CancellationToken ct) =>
        options.Value.LoginEnabled
            ? SendAsync(user, string.Format(options.Value.LoginTemplate, Now(), requestContext.IpAddress ?? "-"), ct)
            : Task.CompletedTask;

    public Task PasswordChangedAsync(PanelUser user, CancellationToken ct) =>
        options.Value.PasswordChangedEnabled
            ? SendAsync(user, string.Format(options.Value.PasswordChangedTemplate, Now()), ct)
            : Task.CompletedTask;

    private string Now() => timeProvider.GetLocalNow().DateTime.ToString("yyyy-MM-dd HH:mm");

    private async Task SendAsync(PanelUser user, string message, CancellationToken ct)
    {
        try
        {
            if (!await sms.SendNoticeAsync(user.Mobile.Value, message, ct))
                logger.LogWarning("Notice SMS to user {PanelUserId} was not sent", user.Id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Notice SMS to user {PanelUserId} failed", user.Id);
        }
    }
}
