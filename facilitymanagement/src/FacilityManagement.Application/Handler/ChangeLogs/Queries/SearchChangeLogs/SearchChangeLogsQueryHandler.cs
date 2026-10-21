using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.ChangeLogs.Queries.SearchChangeLogs;

public sealed class SearchChangeLogsQueryHandler : ChangeLogHandlerBase, IBaseHandler<SearchChangeLogsQuery, BaseMessageResponse<FacilityPagedResponse<ChangeLogItemDto>>>
{
    public SearchChangeLogsQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<FacilityPagedResponse<ChangeLogItemDto>>> Handle(SearchChangeLogsQuery request, CancellationToken ct)
    {
        var query = Filter(request.Category, request.CompanyId, request.PanelUserId, request.From, request.To, request.Term);
        var (page, size) = Paging(request.Page, request.PageSize, defaultSize: 50);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(l => l.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var canRestore = Permissions.HasAnywhere(K.AuditRestore);
        return Ok(Page(items.Select(l => ToDto(l, canRestore)).ToList(), total, page, size));
    }
}
