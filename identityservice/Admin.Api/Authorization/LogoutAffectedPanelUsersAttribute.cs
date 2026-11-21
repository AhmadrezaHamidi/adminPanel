#nullable enable
using OmidBank.Common.Authorization;
using IdentityService.Domain.Services.UserManagementPanel;
using Microsoft.AspNetCore.Mvc.Filters;
using OmidBank.Common.Cache;

namespace Admin.Api.Authorization;

/// <summary>
/// معیار دسترسی ۶: «در صورت هرگونه تغییر در سطح دسترسی کاربران، آن کاربر از سامانه لاگ اوت شود».
/// روی endpointهای تغییر دسترسی: کاربرانی که دسترسی‌شان عوض شده (قبل و بعد از تغییر) پیدا می‌شوند و
/// نشست‌شان باطل می‌شود: کلید Redis ورود (TosanUserSessionId) پاک و ActiveToken غیرفعال. کاربر جاری خارج نمی‌شود.
/// شناسهٔ هدف از route «id» خوانده می‌شود. کوئری‌ها در IPanelAccessQueryRepository.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class LogoutAffectedPanelUsersAttribute(PanelAccessTarget target) : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var repository = context.HttpContext.RequestServices.GetRequiredService<IPanelAccessQueryRepository>();
        var id = context.RouteData.Values.TryGetValue("id", out var raw) && int.TryParse(raw?.ToString(), out var v) ? v : (int?)null;

        var before = await AffectedAsync(repository, id, context.HttpContext.RequestAborted);
        var executed = await next();
        if (executed.Exception is not null || executed.Result is ObjectResult { StatusCode: >= 400 })
            return;

        // بعد از ساخت (POST) شناسه در route نیست؛ نقش/دسترسی تازه هنوز کاربری ندارد مگر در همان درخواست، که از بدنه خوانده نمی‌شود
        var after = await AffectedAsync(repository, id, context.HttpContext.RequestAborted);
        var actor = context.HttpContext.GetPanelAccess()?.PanelUserId;
        var userIds = before.Union(after).Where(u => u != actor).ToList();
        if (userIds.Count > 0)
            await RevokeAsync(repository, context.HttpContext.RequestServices.GetRequiredService<IRedisCacheManager>(), userIds,
                context.HttpContext.RequestAborted);
    }

    private async Task<List<int>> AffectedAsync(IPanelAccessQueryRepository repository, int? id, CancellationToken ct)
    {
        if (id is null) return [];
        return target switch
        {
            PanelAccessTarget.User => [id.Value],
            PanelAccessTarget.Role => await repository.GetPanelUserIdsByRoleAsync(id.Value, ct),
            _ => await repository.GetPanelUserIdsByMenuAsync(id.Value, ct),
        };
    }

    /// <summary>نشست‌های فعال کاربر: کلید Redis هر توکن پاک (از ActiveToken و از لیست Admin:PanelSessions)، سپس ActiveTokenها غیرفعال.</summary>
    public static async Task RevokeAsync(IPanelAccessQueryRepository repository, IRedisCacheManager cache, List<int> userIds,
        CancellationToken ct)
    {
        foreach (var token in await repository.GetActiveTokensAsync(userIds, ct))
            cache.Remove(string.Format(CacheKey.TosanUserSessionId, token));
        foreach (var userId in userIds)
        {
            var sessionsKey = $"Admin:PanelSessions:{userId}";
            foreach (var token in cache.Read<List<string>>(sessionsKey) ?? [])
                cache.Remove(string.Format(CacheKey.TosanUserSessionId, token));
            cache.Remove(sessionsKey);
        }
        await repository.DeactivateActiveTokensAsync(userIds, ct);
    }
}

public enum PanelAccessTarget
{
    /// <summary>route id = PanelUser.Id</summary>
    User,
    /// <summary>route id = Role.Id (نقش یا گروه)</summary>
    Role,
    /// <summary>route id = PanelMenu.Id (ردیف دسترسی)</summary>
    Menu,
}
