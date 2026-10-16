using System.Text.Json;
using IdentityService.Application.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;
using Microsoft.AspNetCore.Http;

namespace IdentityService.Application.Common;

/// <summary>ثبت لاگ امنیتی. ذخیره با همان SaveChanges عملیات اصلی انجام می‌شود.</summary>
public interface ISecurityAudit
{
    /// <param name="before">وضعیت قبل؛ رمز/هش/توکن را هرگز پاس نده.</param>
    /// <param name="actorIdOverride">برای Login که هنوز کاربر جاری ندارد.</param>
    Task RecordAsync(string action, string targetType, string? targetId, object? before, object? after,
        CancellationToken cancellationToken, int? actorIdOverride = null);
}

public sealed class SecurityAudit(
    IPanelSecurityAuditRepository repository,
    ICurrentPanelUser currentUser,
    IHttpContextAccessor httpContextAccessor,
    TimeProvider clock) : ISecurityAudit
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task RecordAsync(string action, string targetType, string? targetId, object? before, object? after,
        CancellationToken cancellationToken, int? actorIdOverride = null)
    {
        var http = httpContextAccessor.HttpContext;
        var userAgent = http?.Request.Headers.UserAgent.ToString();

        var entry = PanelSecurityAuditLogEntity.Create(
            action,
            actorIdOverride ?? currentUser.ValueOrNull?.Id,
            targetType,
            targetId,
            before is null ? null : JsonSerializer.Serialize(before, Json),
            after is null ? null : JsonSerializer.Serialize(after, Json),
            http?.Connection.RemoteIpAddress?.ToString(),
            string.IsNullOrEmpty(userAgent) ? null : userAgent[..Math.Min(userAgent.Length, 300)],
            clock.GetUtcNow().UtcDateTime);

        return repository.AddAsync(entry, cancellationToken);
    }
}
