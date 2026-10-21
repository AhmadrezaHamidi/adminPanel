using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Queries.GetBasicInfo;

public sealed class GetBasicInfoQueryHandler : FacilityPanelHandlerBase, IBaseHandler<GetBasicInfoQuery, BaseMessageResponse<BasicInfoDto>>
{
    public GetBasicInfoQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<BasicInfoDto>> Handle(GetBasicInfoQuery request, CancellationToken ct) =>
        Ok((await SettingsAsync(request.SchemeId, ct)).ToDto());
}
