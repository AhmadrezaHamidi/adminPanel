using IdentityService.Domain.Entity.UserManagement.SecurityEvents;
using static OmidBank.Common.Enums;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel;

// ══════════════════════════════════════════════════════════════════════════
// پنتست WSTG-CONF-12 / LOG-01..05: گزارش فقط-خواندنی رویدادهای امنیتی پنل
// GET UserManagement/SecurityEvents?panelUserId=&userName=&eventType=&success=&from=&to=&page=&pageSize=
// ══════════════════════════════════════════════════════════════════════════

public sealed record PanelSecurityEventItem(
    long Id,
    PanelSecurityEventType EventType,
    string EventTitle,
    bool Success,
    int? PanelUserId,
    string? UserName,
    int? ActorUserId,
    string? IpAddress,
    string? UserAgent,
    string? Path,
    string? Reason,
    DateTime CreatedAt);

public sealed class SearchSecurityEventsQueryHandler
    : IBaseHandler<SearchSecurityEventsQuery, BaseMessageResponse<PagedResult<PanelSecurityEventItem>>>
{
    private readonly IPanelSecurityEventRepository _repository;

    public SearchSecurityEventsQueryHandler(IPanelSecurityEventRepository repository) => _repository = repository;

    public async Task<BaseMessageResponse<PagedResult<PanelSecurityEventItem>>> Handle(
        SearchSecurityEventsQuery query, CancellationToken cancellationToken)
    {
        if (query.From is { } from && query.To is { } to && from > to)
            return PanelUserRules.Fail<PagedResult<PanelSecurityEventItem>>(EResponseStatusCode.WrongParameters,
                "تاریخ شروع از تاریخ پایان بزرگ‌تر است.");

        var filter = new PanelSecurityEventFilter(query.PanelUserId, query.UserName, query.EventType, query.Success,
            query.From, query.To, query.Page, query.PageSize);
        var (items, total) = await _repository.SearchAsync(filter, cancellationToken);

        var response = MessageResponse.GenerateMessageResponse<PagedResult<PanelSecurityEventItem>>(EResponseStatusCode.DoneSuccessfully);
        response.Data = new PagedResult<PanelSecurityEventItem>(
            items.Select(e => new PanelSecurityEventItem(e.Id, e.EventType, Title(e.EventType), e.Success, e.PanelUserId,
                e.UserName, e.ActorUserId, e.IpAddress, e.UserAgent, e.Path, e.Reason, e.CreatedAt)).ToList(),
            total, query.Page <= 0 ? 1 : query.Page, query.PageSize <= 0 ? 20 : Math.Min(query.PageSize, 100));
        return response;
    }

    private static string Title(PanelSecurityEventType type) => type switch
    {
        PanelSecurityEventType.LoginSuccess => "ورود موفق",
        PanelSecurityEventType.LoginFailed => "ورود ناموفق",
        PanelSecurityEventType.Logout => "خروج",
        PanelSecurityEventType.OtpFailed => "کد تأیید اشتباه",
        PanelSecurityEventType.PasswordChanged => "تغییر رمز",
        PanelSecurityEventType.PasswordChangeFailed => "تغییر رمز ناموفق",
        PanelSecurityEventType.PasswordReset => "بازنشانی رمز توسط ادمین",
        PanelSecurityEventType.UserLocked => "قفل شدن کاربر",
        PanelSecurityEventType.IpLocked => "محدودیت IP",
        PanelSecurityEventType.AccessDenied => "عدم دسترسی",
        PanelSecurityEventType.SessionRevoked => "ابطال نشست",
        PanelSecurityEventType.UserStatusChanged => "فعال/غیرفعال شدن کاربر",
        _ => type.ToString(),
    };
}

public sealed record SearchSecurityEventsQuery(
    int? PanelUserId,
    string? UserName,
    PanelSecurityEventType? EventType,
    bool? Success,
    DateTime? From,
    DateTime? To,
    int Page = 1,
    int PageSize = 20)
    : BaseQuery<BaseMessageResponse<PagedResult<PanelSecurityEventItem>>>;
