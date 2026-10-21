using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Commands.CreatePersonnel;

public sealed class CreatePersonnelCommandHandler : PersonnelHandlerBase, IBaseHandler<CreatePersonnelCommand, BaseMessageResponse<PersonnelDetailsDto>>
{
    public CreatePersonnelCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<PersonnelDetailsDto>> Handle(CreatePersonnelCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.PersonnelCreate);
        EnsureActive(company);
        var data = new PersonnelData(request.FullName, request.NationalCode, request.Mobile, request.PersonnelCode, request.HireDate, request.Priority).Normalize(Today);
        await EnsureUniqueAsync(company.Id, data.NationalCode, null, ct);
        var person = PersonnelRules.Create(company.Id, data, Me, Now);
        PersonnelRepository.Add(person);
        Log(ChangeLogCategory.Personnel, "معرفی پرسنل", $"{person.FullName} ({company.Name})", company);
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(person.ToDetails(false));
    }
}
