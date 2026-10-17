using System.Text.Json;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using FacilityService.Contracts.Common;
using FacilityService.Contracts.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.ChangeLogs.Shared;

/// <summary>عضوهای مشترک Handlerهای این بخش (قبلاً در ChangeLogHandlers).</summary>
public abstract class ChangeLogHandlerBase(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time) : FacilityPanelHandlerBase(db, user, time)
{
    /// <summary>Q16 (2026-10-16): بازگردانی فعلاً ساخته نمی‌شود؛ بعداً فقط ویرایش شرکت/پرسنل و تنظیمات طرح. با روشن‌کردن این مقدار، منطق قبلی دوباره فعال می‌شود.</summary>
    protected const bool RestoreEnabled = false;

    protected IQueryable<ChangeLog> Scoped() =>
        Permissions.ScopeFor(K.AuditView).Apply(Db.ChangeLogs.AsQueryable(), l => l.BranchCode, l => l.CompanyId.ToString());

    protected IQueryable<ChangeLog> Filter(ChangeLogCategory? category, long? companyId, int? userId, DateTime? from, DateTime? to)
    {
        var q = Scoped();
        if (category != null) q = q.Where(l => l.Category == category);
        if (companyId != null) q = q.Where(l => l.CompanyId == companyId);
        if (userId != null) q = q.Where(l => l.UserId == userId);
        if (from != null) q = q.Where(l => l.At >= from);
        if (to != null) q = q.Where(l => l.At <= to);
        return q;
    }

    protected ChangeLogItemDto ToDto(ChangeLog l, bool canRestore) =>
        new(l.Id, l.At, l.User.ToDto(), l.Category, l.Action, l.Details, l.Before, l.After, l.CompanyId, RestoreEnabled && canRestore && l.CanRestore, l.RestoredAt);
}
