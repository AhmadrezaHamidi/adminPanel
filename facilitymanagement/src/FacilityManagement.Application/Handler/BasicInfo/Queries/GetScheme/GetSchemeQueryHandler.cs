using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Queries.GetScheme;

public sealed class GetSchemeQueryHandler : SchemeHandlerBase, IBaseHandler<GetSchemeQuery, BaseMessageResponse<SchemeFormDto>>
{
    public GetSchemeQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<SchemeFormDto>> Handle(GetSchemeQuery request, CancellationToken ct)
    {
        var scheme = await SchemeRepository.Schemes.FirstOrDefaultAsync(s => s.Id == request.SchemeId, ct)
                     ?? throw FacilityDomainException.NotFound("طرح یافت نشد.");
        return Ok(await FormAsync(scheme, ct));
    }
}
