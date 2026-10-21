using FacilityManagement.Contracts.Services.Storage;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Commands.DeletePersonnel;

public sealed class DeletePersonnelCommandHandler : PersonnelHandlerBase, IBaseHandler<DeletePersonnelCommand, BaseMessageResponse<bool>>
{
    private readonly IFacilityFileStorage _storage;

    public DeletePersonnelCommandHandler(FacilityHandlerServices services, IFacilityFileStorage storage) : base(services)
    {
        _storage = storage;
    }

    public async Task<BaseMessageResponse<bool>> Handle(DeletePersonnelCommand request, CancellationToken ct)
    {
        var (person, company) = await PersonAsync(request.Id, ct, K.PersonnelDelete);
        var locked = await IsLockedAsync(person.Id, ct);
        if (locked) throw Invalid("این فرد در درخواست وام استفاده شده و حذف او ممکن نیست.");
        var file = await StoreAsync(_storage, request.File, FileRules.LetterExtensions, FileRules.FiveMb, required: true, ct);
        var before = person.Delete(request.Description, file!, locked, Me, Now);
        Log(ChangeLogCategory.Personnel, "حذف پرسنل", $"{person.FullName} — {request.Description.Trim()}", company,
            new { status = before }, new { status = PersonnelStatus.Deleted }, RestorePersonnelDelete, new PersonnelRestorePayload(person.Id, before));
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(true);
    }
}
