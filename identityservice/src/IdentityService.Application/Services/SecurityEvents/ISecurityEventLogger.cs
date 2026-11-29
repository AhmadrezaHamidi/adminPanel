using IdentityService.Domain.Entity.UserManagement.SecurityEvents;

namespace IdentityService.Application.Services.SecurityEvents;

/// <summary>
/// پنتست WSTG-CONF-12 / LOG-01..05: ثبت رویداد امنیتی پنل.
/// IP، User-Agent، مسیر و کاربر انجام‌دهنده (ادمین) را خودش از HttpContext می‌خواند.
/// هم در جدول PanelSecurityEvent (Identity DB) و هم با ILogger (Serilog ← Elastic) ثبت می‌کند.
/// هیچ‌وقت exception بیرون نمی‌دهد: خطای ثبت لاگ نباید ورود یا تغییر رمز را خراب کند.
///
/// LOG-04: در reason هرگز رمز، OTP یا توکن ننویسید؛ فقط علت کوتاه (مثلاً «رمز اشتباه»).
/// </summary>
public interface ISecurityEventLogger
{
    Task LogAsync(
        PanelSecurityEventType eventType,
        bool success,
        int? panelUserId = null,
        string? userName = null,
        string? reason = null);
}
