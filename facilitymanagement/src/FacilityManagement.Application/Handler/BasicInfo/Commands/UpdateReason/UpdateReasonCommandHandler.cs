using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Commands.UpdateReason;

public sealed class UpdateReasonCommandHandler : FacilityPanelHandlerBase, IBaseHandler<UpdateReasonCommand, BaseMessageResponse<ReasonDto>>
{
    public UpdateReasonCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<ReasonDto>> Handle(UpdateReasonCommand request, CancellationToken ct)
    {
        var reason = await SchemeRepository.Reasons.FirstOrDefaultAsync(r => r.Id == request.Id && r.SchemeId == request.SchemeId, ct)
                     ?? throw FacilityDomainException.NotFound("مورد یافت نشد.");
        var before = reason.Title;
        reason.Update(request.Title, request.IsActive, request.SortOrder);
        Log(ChangeLogCategory.BasicInfo, "ویرایش فهرست اطلاعات پایه", reason.Title, null, new { title = before }, new { title = reason.Title, reason.IsActive });
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(reason.ToDto());
    }
}
