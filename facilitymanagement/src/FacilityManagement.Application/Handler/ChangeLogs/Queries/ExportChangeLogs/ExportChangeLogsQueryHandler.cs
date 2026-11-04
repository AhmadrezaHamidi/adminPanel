using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.ChangeLogs.Queries.ExportChangeLogs;

public sealed class ExportChangeLogsQueryHandler : ChangeLogHandlerBase, IBaseHandler<ExportChangeLogsQuery, BaseMessageResponse<FileContentDto>>
{
    public ExportChangeLogsQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<FileContentDto>> Handle(ExportChangeLogsQuery request, CancellationToken ct)
    {
        var items = await Filter(request.Category, request.CompanyId, request.PanelUserId, request.From, request.To, request.Term)
            .OrderByDescending(l => l.Id).Take(50_000).ToListAsync(ct);
        var sheet = Xlsx.Build("گزارش تغییرات", new[] { "زمان", "کاربر", "کد کاربر", "شعبه", "دسته", "عملیات", "جزئیات", "مقدار قبلی", "مقدار جدید" },
            items.Select(l => new object?[] { l.At, l.User.UserName, l.User.UserCode, l.User.BranchName, CategoryTitle(l.Category), l.Action, l.Details, l.Before, l.After }));
        return Ok(await ExportAsync($"change-log-{Jalali.Format(Today).Replace('/', '-')}.xlsx", sheet));
    }
}
