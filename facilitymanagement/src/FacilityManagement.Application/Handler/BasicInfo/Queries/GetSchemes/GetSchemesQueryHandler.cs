using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Queries.GetSchemes;

public sealed class GetSchemesQueryHandler : FacilityPanelHandlerBase, IBaseHandler<GetSchemesQuery, BaseMessageResponse<IReadOnlyList<SchemeDto>>>
{
    public GetSchemesQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<IReadOnlyList<SchemeDto>>> Handle(GetSchemesQuery request, CancellationToken ct) =>
        Ok<IReadOnlyList<SchemeDto>>(await SchemeRepository.Schemes.OrderBy(s => s.Id).Select(s => new SchemeDto(s.Id, s.Code, s.Title, s.IsActive)).ToListAsync(ct));
}
