using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Commands.DeleteScheme;

public sealed class DeleteSchemeCommandHandler : FacilityPanelHandlerBase, IBaseHandler<DeleteSchemeCommand, BaseMessageResponse<bool>>
{
    public DeleteSchemeCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<bool>> Handle(DeleteSchemeCommand request, CancellationToken ct)
    {
        var scheme = await SchemeRepository.Schemes.FirstOrDefaultAsync(s => s.Id == request.SchemeId, ct)
                     ?? throw FacilityDomainException.NotFound("طرح یافت نشد.");
        if (!scheme.IsActive) return Ok(true, "این طرح از قبل غیرفعال است.");

        if (await SchemeRepository.Schemes.CountAsync(s => s.IsActive, ct) <= 1)
            throw Invalid("آخرین طرح فعال حذف نمی‌شود؛ باید حداقل یک طرح فعال بماند.");

        var companies = await CompanyRepository.Companies.CountAsync(c => c.SchemeId == scheme.Id && c.DeletedAt == null, ct);
        if (companies > 0)
            throw Invalid($"این طرح {PersianText.Number(companies)} شرکت فعال دارد و حذف نمی‌شود؛ ابتدا قرارداد آن‌ها را لغو کنید.");

        scheme.Deactivate();
        Log(ChangeLogCategory.BasicInfo, "حذف طرح", $"طرح {scheme.Title}", null, new { isActive = true }, new { isActive = false });
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(true, "طرح حذف شد.");
    }
}
