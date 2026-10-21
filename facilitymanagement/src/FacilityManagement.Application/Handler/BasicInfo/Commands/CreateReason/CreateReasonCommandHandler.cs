using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Commands.CreateReason;

public sealed class CreateReasonCommandHandler : FacilityPanelHandlerBase, IBaseHandler<CreateReasonCommand, BaseMessageResponse<ReasonDto>>
{
    public CreateReasonCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<ReasonDto>> Handle(CreateReasonCommand request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Type)) throw Invalid("نوع فهرست نامعتبر است.");
        var scheme = await SchemeRepository.Schemes.FirstOrDefaultAsync(s => s.Id == request.SchemeId, ct)
                     ?? throw FacilityDomainException.NotFound("طرح یافت نشد.");
        var title = request.Title.Trim();
        if (await SchemeRepository.Reasons.AnyAsync(r => r.SchemeId == scheme.Id && r.Type == request.Type && r.IsActive && r.Title == title, ct))
            throw Invalid("این عنوان در فهرست همین طرح وجود دارد.");
        var order = await SchemeRepository.Reasons.Where(r => r.SchemeId == scheme.Id && r.Type == request.Type)
            .Select(r => (int?)r.SortOrder).MaxAsync(ct) ?? -1;
        var reason = ReasonRules.Create(scheme.Id, request.Type, title, order + 1);
        SchemeRepository.Add(reason);
        Log(ChangeLogCategory.BasicInfo, "افزودن به فهرست اطلاعات پایه", $"{scheme.Title}: {title}", null);
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(reason.ToDto());
    }
}
