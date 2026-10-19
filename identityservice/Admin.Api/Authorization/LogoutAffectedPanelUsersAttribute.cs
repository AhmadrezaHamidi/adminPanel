#nullable enable
using IdentityService.Common.Authorization;
using IdentityService.Infrastructure.Contexts;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using OmidBank.Common.Cache;

namespace Admin.Api.Authorization;

/// <summary>
/// معیار دسترسی ۶: «در صورت هرگونه تغییر در سطح دسترسی کاربران، آن کاربر از سامانه لاگ اوت شود».
/// روی endpointهای تغییر دسترسی: کاربرانی که دسترسی‌شان عوض شده (قبل و بعد از تغییر) پیدا می‌شوند و
/// نشست‌شان باطل می‌شود: کلید Redis ورود (TosanUserSessionId) پاک و ActiveToken غیرفعال. کاربر جاری خارج نمی‌شود.
/// شناسهٔ هدف از route «id» خوانده می‌شود.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class LogoutAffectedPanelUsersAttribute(PanelAccessTarget target) : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDBContext>();
        var id = context.RouteData.Values.TryGetValue("id", out var raw) && int.TryParse(raw?.ToString(), out var v) ? v : (int?)null;

        var before = await AffectedAsync(db, id, context.HttpContext.RequestAborted);
        var executed = await next();
        if (executed.Exception is not null || executed.Result is ObjectResult { StatusCode: >= 400 })
            return;

        // بعد از ساخت (POST) شناسه در route نیست؛ نقش/دسترسی تازه هنوز کاربری ندارد مگر در همان درخواست، که از بدنه خوانده نمی‌شود
        var after = await AffectedAsync(db, id, context.HttpContext.RequestAborted);
        var actor = context.HttpContext.GetPanelAccess()?.PanelUserId;
        var userIds = before.Union(after).Where(u => u != actor).ToList();
        if (userIds.Count > 0)
            await RevokeAsync(db, context.HttpContext.RequestServices.GetRequiredService<IRedisCacheManager>(), userIds,
                context.HttpContext.RequestAborted);
    }

    private async Task<List<int>> AffectedAsync(ApplicationDBContext db, int? id, CancellationToken ct)
    {
        if (id is null) return [];
        return target switch
        {
            PanelAccessTarget.User => [id.Value],
            PanelAccessTarget.Role => await db.PanelUserRole.AsNoTracking().Where(ur => ur.RoleId == id)
                .Select(ur => ur.PanelUserId).ToListAsync(ct),
            _ => await db.RolePanelMenu.AsNoTracking().Where(rm => rm.PanelMenuId == id)
                .SelectMany(rm => rm.Role.PanelUserRoles.Select(ur => ur.PanelUserId)).Distinct().ToListAsync(ct),
        };
    }

    /// <summary>نشست‌های فعال کاربر: ActiveToken با شمارهٔ موبایل شخص همان کاربر (ActiveToken ستون کاربر ندارد).</summary>
    private static async Task RevokeAsync(ApplicationDBContext db, IRedisCacheManager cache, List<int> userIds, CancellationToken ct)
    {
        var mobiles = await db.PanelUser.AsNoTracking().Where(u => userIds.Contains(u.Id))
            .Select(u => u.Person.MobileNumber).Where(m => m != null).ToListAsync(ct);
        if (mobiles.Count == 0) return;

        var active = db.ActiveTokens.Where(t => t.IsActive && mobiles.Contains(t.MobileNumber));
        foreach (var token in await active.Select(t => t.Token).ToListAsync(ct))
            if (!string.IsNullOrEmpty(token))
                cache.Remove(string.Format(CacheKey.TosanUserSessionId, token));
        await active.ExecuteUpdateAsync(s => s.SetProperty(t => t.IsActive, false), ct);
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
