using System.Text.Json;
using FacilityService.Application.AdminPanel.Contracts;
using FacilityService.Application.AdminPanel.Contracts.ChangeLogs;
using FacilityService.Application.AdminPanel.Data;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.AdminPanel.Handlers;

/// <summary>
/// تب «گزارش تغییرات» — US-A4. رکورد مربوط به شرکت در دامنهٔ همان شرکت دیده می‌شود؛ رکورد بدون شرکت (اطلاعات پایه) فقط برای دامنهٔ سراسری.
/// بازگردانی ⚠ Q16: فعلاً «ثبت میانگین موجودی» و «حذف پرسنل».
/// </summary>
public sealed class ChangeLogHandlers(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time)
    : FacilityPanelHandlerBase(db, user, time),
      IRequestHandler<SearchChangeLogsQuery, FacilityBaseMessageResponse<FacilityPagedResponse<ChangeLogItemDto>>>,
      IRequestHandler<ExportChangeLogsQuery, FacilityBaseMessageResponse<FileUpload>>,
      IRequestHandler<RestoreChangeCommand, FacilityBaseMessageResponse<ChangeLogItemDto>>
{
    private IQueryable<ChangeLog> Scoped() =>
        Permissions.ScopeFor(K.AuditView).Apply(Db.ChangeLogs.AsQueryable(), l => l.BranchCode, l => l.CompanyId.ToString());

    private IQueryable<ChangeLog> Filter(ChangeLogCategory? category, long? companyId, int? userId, DateTime? from, DateTime? to)
    {
        var q = Scoped();
        if (category != null) q = q.Where(l => l.Category == category);
        if (companyId != null) q = q.Where(l => l.CompanyId == companyId);
        if (userId != null) q = q.Where(l => l.UserId == userId);
        if (from != null) q = q.Where(l => l.At >= from);
        if (to != null) q = q.Where(l => l.At <= to);
        return q;
    }

    private ChangeLogItemDto ToDto(ChangeLog l, bool canRestore) =>
        new(l.Id, l.At, l.User.ToDto(), l.Category, l.Action, l.Details, l.Before, l.After, l.CompanyId, canRestore && l.CanRestore, l.RestoredAt);

    public async Task<FacilityBaseMessageResponse<FacilityPagedResponse<ChangeLogItemDto>>> Handle(SearchChangeLogsQuery request, CancellationToken ct)
    {
        var query = Filter(request.Category, request.CompanyId, request.PanelUserId, request.From, request.To);
        var term = request.Term?.Trim();
        if (!string.IsNullOrEmpty(term)) query = query.Where(l => l.Action.Contains(term) || l.Details.Contains(term));
        var (page, size) = Paging(request.Page, request.PageSize, defaultSize: 50);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(l => l.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var canRestore = Permissions.HasAnywhere(K.AuditRestore);
        return Ok(Page(items.Select(l => ToDto(l, canRestore)).ToList(), total, page, size));
    }

    public async Task<FacilityBaseMessageResponse<FileUpload>> Handle(ExportChangeLogsQuery request, CancellationToken ct)
    {
        var items = await Filter(request.Category, request.CompanyId, null, request.From, request.To).OrderByDescending(l => l.Id).Take(50_000).ToListAsync(ct);
        return Ok(Csv.File("change-log.csv", ["زمان", "کاربر", "کد کاربر", "شعبه", "عملیات", "جزئیات", "مقدار قبلی", "مقدار جدید"],
            items.Select(l => new object?[] { l.At, l.User.UserName, l.User.UserCode, l.User.BranchName, l.Action, l.Details, l.Before, l.After })));
    }

    public async Task<FacilityBaseMessageResponse<ChangeLogItemDto>> Handle(RestoreChangeCommand request, CancellationToken ct)
    {
        var entry = await Scoped().FirstOrDefaultAsync(l => l.Id == request.Id, ct) ?? throw FacilityDomainException.NotFound("رکورد یافت نشد.");
        if (!entry.CanRestore) throw Invalid("این عملیات قابل بازگردانی نیست.");
        Company? company = null;
        switch (entry.RestoreKind)
        {
            case CompanyBalanceHandlers.RestoreBalances:
            {
                var payload = JsonSerializer.Deserialize<BalancesRestorePayload>(entry.RestorePayload!, Json)!;
                company = await CompanyInScopeAsync(payload.CompanyId, ct, K.AuditRestore);
                company.RestoreBalances(payload.Balances, Me, Now);
                break;
            }
            case PersonnelHandlers.RestorePersonnelDelete:
            {
                var payload = JsonSerializer.Deserialize<PersonnelRestorePayload>(entry.RestorePayload!, Json)!;
                var person = await Db.Personnel.Include(p => p.History).FirstOrDefaultAsync(p => p.Id == payload.PersonnelId, ct)
                             ?? throw FacilityDomainException.NotFound("پرسنل یافت نشد.");
                company = await CompanyInScopeAsync(person.CompanyId, ct, K.AuditRestore);
                if (await Db.Personnel.AnyAsync(p => p.CompanyId == person.CompanyId && p.Id != person.Id && p.Status != PersonnelStatus.Deleted && p.NationalCode == person.NationalCode, ct))
                    throw Invalid("فرد دیگری با همین کد ملی در شرکت ثبت شده و بازگردانی ممکن نیست.");
                person.Undelete(payload.Status, Me, Now);
                break;
            }
            default:
                throw Invalid("این عملیات قابل بازگردانی نیست.");
        }
        entry.MarkRestored(Now);
        Log(entry.Category, "بازگردانی", $"{entry.Action} — {request.Description.Trim()}", company);
        await Db.SaveChangesAsync(ct);
        return Ok(ToDto(entry, true));
    }
}
