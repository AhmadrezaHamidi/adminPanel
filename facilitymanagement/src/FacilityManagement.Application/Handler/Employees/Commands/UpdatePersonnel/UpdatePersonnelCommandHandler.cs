using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Commands.UpdatePersonnel;

public sealed class UpdatePersonnelCommandHandler : PersonnelHandlerBase, IBaseHandler<UpdatePersonnelCommand, BaseMessageResponse<PersonnelDetailsDto>>
{
    public UpdatePersonnelCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<PersonnelDetailsDto>> Handle(UpdatePersonnelCommand request, CancellationToken ct)
    {
        var (person, company) = await PersonAsync(request.Id, ct, K.PersonnelEdit);
        person.EnsureRowVersion(request.RowVersion);
        var data = new PersonnelData(request.FullName, request.NationalCode, request.Mobile, request.PersonnelCode, request.HireDate, request.Priority).Normalize(Today);
        await EnsureUniqueAsync(company.Id, data.NationalCode, person.Id, ct);
        var before = new { person.FullName, person.NationalCode, person.Mobile, person.PersonnelCode, person.HireDate, person.Priority, person.Status };
        person.Edit(data, await IsLockedAsync(person.Id, ct), Me, Now);
        Log(ChangeLogCategory.Personnel, "ویرایش پرسنل", person.FullName, company,
            before, new { person.FullName, person.NationalCode, person.Mobile, person.PersonnelCode, person.HireDate, person.Priority, person.Status },
            RestoreKinds.PersonnelEdit, new PersonnelEditRestorePayload(person.Id, person.Version, before.FullName, before.NationalCode,
                before.Mobile, before.PersonnelCode, before.HireDate, before.Priority));
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(person.ToDetails(false));
    }
}
