using IdentityService.Domain.Entity.UserManagement.SecurityEvents;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OmidBank.Common.Authorization;

namespace IdentityService.Application.Services.SecurityEvents;

/// <inheritdoc />
public sealed class SecurityEventLogger : ISecurityEventLogger
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<SecurityEventLogger> _logger;

    public SecurityEventLogger(IServiceScopeFactory scopeFactory, IHttpContextAccessor httpContextAccessor, ILogger<SecurityEventLogger> logger)
    {
        _scopeFactory = scopeFactory;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task LogAsync(PanelSecurityEventType eventType, bool success, int? panelUserId = null, string? userName = null, string? reason = null)
    {
        PanelSecurityEventEntity securityEvent;
        try
        {
            var http = _httpContextAccessor.HttpContext;
            var actorId = http?.GetPanelAccess()?.PanelUserId; // فقط در APIهای [RequirePermission] پر است

            securityEvent = PanelSecurityEventEntity.Create(
                eventType,
                success,
                panelUserId,
                userName,
                actorUserId: actorId == panelUserId ? null : actorId,
                ipAddress: http?.Connection.RemoteIpAddress?.ToString(),
                userAgent: http?.Request.Headers.UserAgent.ToString(),
                path: http is null ? null : $"{http.Request.Method} {http.Request.Path}",
                reason);

            // Serilog ← Elastic (CONF-12). فیلدها structured هستند تا در Kibana فیلتر شوند.
            _logger.Log(success ? LogLevel.Information : LogLevel.Warning,
                "SecurityEvent {SecurityEventType} Success={Success} PanelUserId={PanelUserId} UserName={UserName} ActorUserId={ActorUserId} Ip={Ip} Path={Path} Reason={Reason}",
                securityEvent.EventType, securityEvent.Success, securityEvent.PanelUserId, securityEvent.UserName,
                securityEvent.ActorUserId, securityEvent.IpAddress, securityEvent.Path, securityEvent.Reason);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SecurityEvent {SecurityEventType} could not be built", eventType);
            return;
        }

        try
        {
            // scope جدا: SaveChanges این لاگ، تغییرات نیمه‌کارهٔ handler را ذخیره نمی‌کند و خطایش DbContext آن را خراب نمی‌کند.
            // CancellationToken.None: اگر کلاینت درخواست را قطع کرد، لاگ باز هم ثبت شود.
            using var scope = _scopeFactory.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<IPanelSecurityEventRepository>();
            await repository.AddAsync(securityEvent, CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SecurityEvent {SecurityEventType} could not be saved to PanelSecurityEvent", eventType);
        }
    }
}
