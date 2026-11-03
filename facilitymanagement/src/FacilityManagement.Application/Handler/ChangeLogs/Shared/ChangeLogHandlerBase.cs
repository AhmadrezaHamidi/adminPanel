using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.ChangeLogs.Shared;

/// <summary>عضوهای مشترک Handlerهای این بخش (قبلاً در ChangeLogHandlers).</summary>
public abstract class ChangeLogHandlerBase : FacilityPanelHandlerBase
{
    protected ChangeLogHandlerBase(FacilityHandlerServices services) : base(services)
    {
    }

    /// <summary>
    /// Q16 (تصمیم ۲۰۲۶-۱۰-۲۱): بازگردانی فعال است، فقط برای ویرایش و حذف دادهٔ ثابت (RestoreKinds).
    /// تصمیم‌های تأیید/رد، عملیات وام و لغو قرارداد قابل بازگردانی نیستند.
    /// </summary>
    protected const bool RestoreEnabled = true;

    /// <summary>
    /// دامنهٔ گزارش تغییرات. ردیف‌های «پرسنل» فقط برای کسی است که پرسنل همان شرکت را می‌بیند؛
    /// کاربر شعبه (بدون دسترسی پرسنل) آن‌ها را نمی‌بیند.
    /// </summary>
    protected IQueryable<ChangeLogEntity> Scoped()
    {
        IQueryable<ChangeLogEntity> In(string key) =>
            Permissions.ScopeFor(key).Apply(ChangeLogRepository.ChangeLogs, l => l.BranchCode, l => l.CompanyId.ToString());
        var personnel = In(K.PersonnelView).Select(l => l.Id)
            .Union(In(K.PersonnelCreate).Select(l => l.Id))
            .Union(In(K.PersonnelEdit).Select(l => l.Id));
        var scoped = In(K.AuditView).Where(l => l.Category != ChangeLogCategory.Personnel || personnel.Contains(l.Id));

        // فیدبک میثاق: کاربر شعبه/شرکت فقط کارهای خودش را می‌بیند؛ ادمین و شعبهٔ دیجیتال (دامنهٔ سراسری) همه را
        if (!Permissions.ScopeFor(K.AuditView).All)
        {
            var me = User.PanelUserId;
            scoped = scoped.Where(l => l.UserId == me);
        }
        return scoped;
    }

    /// <summary>
    /// فیلترها یک جا، چون خروجی اکسل باید دقیقاً همان چیزی باشد که کاربر در جدول می‌بیند؛
    /// قبلاً جستجوی متنی و فیلتر کاربر در خروجی اعمال نمی‌شد.
    /// </summary>
    protected IQueryable<ChangeLogEntity> Filter(ChangeLogCategory? category, long? companyId, int? userId,
        DateTime? from, DateTime? to, string? term = null)
    {
        var q = Scoped();
        if (category != null) q = q.Where(l => l.Category == category);
        if (companyId != null) q = q.Where(l => l.CompanyId == companyId);
        if (userId != null) q = q.Where(l => l.UserId == userId);
        if (from != null) q = q.Where(l => l.At >= from);
        if (to != null) q = q.Where(l => l.At <= to);
        var text = term?.Trim();
        if (!string.IsNullOrEmpty(text)) q = q.Where(l => l.Action.Contains(text) || l.Details.Contains(text));
        return q;
    }

    protected static string CategoryTitle(ChangeLogCategory category) => category switch
    {
        ChangeLogCategory.Company => "شرکت",
        ChangeLogCategory.Personnel => "پرسنل",
        ChangeLogCategory.Loan => "وام",
        ChangeLogCategory.User => "کاربران",
        ChangeLogCategory.BasicInfo => "اطلاعات پایه",
        _ => category.ToString(),
    };

    protected ChangeLogItemDto ToDto(ChangeLogEntity l, bool canRestore) =>
        new(l.Id, l.At, l.User.ToDto(), l.Category, l.Action, $"{l.Action} — {l.Details}", l.Before, l.After, l.CompanyId, RestoreEnabled && canRestore && l.CanRestore, l.RestoredAt);
}
