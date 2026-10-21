using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Queries.GetPlans;

public sealed class GetPlansQueryHandler : FacilityPanelHandlerBase, IBaseHandler<GetPlansQuery, BaseMessageResponse<PlanListDto>>
{
    public GetPlansQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<PlanListDto>> Handle(GetPlansQuery request, CancellationToken ct)
    {
        var settings = await SettingsAsync(request.SchemeId, ct);
        var plans = settings.Plans.Where(p => p.IsActive)
            .OrderBy(p => p.ContractType).ThenBy(p => p.TermMonths).ThenBy(p => p.Rate).Select(p => p.ToDto()).ToList();
        return Ok(new PlanListDto(settings.MaxPlansPerCompany, plans));
    }
}
