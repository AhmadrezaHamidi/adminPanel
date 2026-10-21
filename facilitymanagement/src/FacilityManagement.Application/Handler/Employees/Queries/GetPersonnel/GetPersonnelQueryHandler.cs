using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Queries.GetPersonnel;

public sealed class GetPersonnelQueryHandler : PersonnelHandlerBase, IBaseHandler<GetPersonnelQuery, BaseMessageResponse<PersonnelDetailsDto>>
{
    public GetPersonnelQueryHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<PersonnelDetailsDto>> Handle(GetPersonnelQuery request, CancellationToken ct)
    {
        var (person, _) = await PersonAsync(request.Id, ct, K.PersonnelView);
        return Ok(person.ToDetails(await IsLockedAsync(person.Id, ct)));
    }
}
