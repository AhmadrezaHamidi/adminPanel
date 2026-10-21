using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Commands.UpdateBasicInfo;

public sealed class UpdateBasicInfoCommandHandler : FacilityPanelHandlerBase, IBaseHandler<UpdateBasicInfoCommand, BaseMessageResponse<BasicInfoDto>>
{
    public UpdateBasicInfoCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<BasicInfoDto>> Handle(UpdateBasicInfoCommand request, CancellationToken ct)
    {
        var settings = await SettingsAsync(request.SchemeId, ct);
        settings.EnsureRowVersion(request.RowVersion);
        var before = Snapshot(settings);
        var restore = SchemeSettingsValues.Of(settings);
        settings.Update(
            request.ContractTypes, request.QardHasanRate, request.MurabahaRates, request.RepaymentTermsMonths,
            request.SalaryFromSepahMultiplierYes, request.SalaryFromSepahMultiplierNo, request.ContractDurationMonths,
            request.GraceMonthsAfterExpiry, request.MaxPlansPerCompany, request.PersonnelIntroductionDelayMonths,
            request.WaitingPeriodDays,
            request.UsableTable?.Select(u => new UsablePercentRow(u.TermMonths, u.ContractType, u.Rate, u.UsablePercent)).ToList());
        var scheme = await SchemeRepository.Schemes.FirstAsync(s => s.Id == request.SchemeId, ct);
        Log(ChangeLogCategory.BasicInfo, "ویرایش اطلاعات پایه", $"تنظیمات طرح {scheme.Title}", null, before, Snapshot(settings),
            RestoreKinds.BasicInfo, new BasicInfoRestorePayload(settings.SchemeId, settings.Version, restore));
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(settings.ToDto());
    }

    /// <summary>همهٔ پارامترهای US-A2 برای مقدار قبلی و جدید گزارش تغییرات (معیار پذیرش ۵).</summary>
    private static object Snapshot(SchemeSettingsEntity s) => new
    {
        ContractTypes = s.ContractTypes.ToList(), s.QardHasanRate, MurabahaRates = s.MurabahaRates.ToList(),
        RepaymentTermsMonths = s.RepaymentTermsMonths.ToList(), s.SalaryFromSepahMultiplierYes, s.SalaryFromSepahMultiplierNo,
        s.ContractDurationMonths, s.GraceMonthsAfterExpiry, s.MaxPlansPerCompany, s.PersonnelIntroductionDelayMonths,
        s.WaitingPeriodDays,
        UsableTable = s.Plans.Where(p => p.IsActive).Select(p => new { p.TermMonths, p.ContractType, p.Rate, p.UsablePercent }).ToList(),
    };
}
