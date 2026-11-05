using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Commands.DeleteReason;

public sealed class DeleteReasonCommandHandler : FacilityPanelHandlerBase, IBaseHandler<DeleteReasonCommand, BaseMessageResponse<bool>>
{
    public DeleteReasonCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<bool>> Handle(DeleteReasonCommand request, CancellationToken ct)
    {
        var reason = await SchemeRepository.Reasons.FirstOrDefaultAsync(r => r.Id == request.Id && r.SchemeId == request.SchemeId, ct)
                     ?? throw FacilityDomainException.NotFound("مورد یافت نشد.");
        reason.Deactivate();
        Log(ChangeLogCategory.BasicInfo, "حذف از فهرست اطلاعات پایه", reason.Title, null);
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(true);
    }
}
