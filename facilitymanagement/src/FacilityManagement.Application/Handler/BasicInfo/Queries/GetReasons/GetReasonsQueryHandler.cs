using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Queries.GetReasons;

public sealed class GetReasonsQueryHandler : FacilityPanelHandlerBase, IBaseHandler<GetReasonsQuery, BaseMessageResponse<IReadOnlyList<ReasonDto>>>
{
    public GetReasonsQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<IReadOnlyList<ReasonDto>>> Handle(GetReasonsQuery request, CancellationToken ct)
    {
        // فهرست غیرفعال‌ها فقط برای کسی که اطلاعات پایه را ویرایش می‌کند
        var includeInactive = request.IncludeInactive && Permissions.HasAnywhere(FacilityPermissionKeys.BasicInfoEdit);
        var schemeId = request.SchemeId > 0 ? request.SchemeId : await DefaultSchemeIdAsync(ct);
        return Ok<IReadOnlyList<ReasonDto>>(await SchemeRepository.Reasons
            .Where(r => r.SchemeId == schemeId && r.Type == request.Type && (includeInactive || r.IsActive))
            .OrderBy(r => r.SortOrder).ThenBy(r => r.Id)
            .Select(r => new ReasonDto(r.Id, r.Type, r.Title, r.IsActive, r.SortOrder)).ToListAsync(ct));
    }
}
