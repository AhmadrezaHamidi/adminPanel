using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Common.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityAlerts;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityAlerts.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.SecurityAlerts;

/// <summary>
/// Counts recent security events against the configured rules. A rule that fires writes a <c>SecurityAlert</c> event, a
/// critical log line (Kibana) and an SMS to the security team. The same rule and key alert once per window, found from the
/// alert events themselves, so two instances running the job do not alert twice.
/// </summary>
public class SecurityAlertService(
    ISecurityEventsQueryRepository events,
    ISecurityEventLog securityLog,
    ISmsSender sms,
    IOptions<SecurityAlertOptions> options,
    TimeProvider timeProvider,
    ILogger<SecurityAlertService> logger) : ISecurityAlertService
{
    public async Task<int> EvaluateAsync(CancellationToken ct)
    {
        var settings = options.Value;
        var since = timeProvider.GetLocalNow().DateTime - settings.Window;
        var raised = 0;

        foreach (var rule in settings.Rules.Where(r => r.Types.Count > 0 && r.Threshold > 0))
        {
            foreach (var (key, count) in await events.CountSinceAsync(rule.Types, rule.By, since, ct))
            {
                if (count < rule.Threshold)
                    continue;

                var reason = string.IsNullOrEmpty(key) ? rule.Name : $"{rule.Name}:{key}";
                if (await events.AlertExistsAsync(reason, since, ct))
                    continue;

                await securityLog.WriteNowAsync(ESecurityEventType.SecurityAlert, false, null, null,
                    $"{reason} ({count} in {settings.Window.TotalMinutes:0} min)", ct);
                logger.LogCritical("SecurityAlert {Rule} Key={Key} Count={Count} WindowMinutes={Window}",
                    rule.Name, key, count, settings.Window.TotalMinutes);
                await NotifyAsync($"هشدار امنیتی پنل: {reason} ({count} رویداد در {settings.Window.TotalMinutes:0} دقیقه)", ct);
                raised++;
            }
        }

        return raised;
    }

    private async Task NotifyAsync(string message, CancellationToken ct)
    {
        foreach (var mobile in options.Value.Mobiles)
        {
            try
            {
                if (!await sms.SendNoticeAsync(mobile, message, ct))
                    logger.LogWarning("Security alert SMS was not sent");
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Security alert SMS failed");
            }
        }
    }
}
