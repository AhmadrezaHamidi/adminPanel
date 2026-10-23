using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using FacilityService.Contracts.Common;
using FacilityService.Contracts.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.BasicInfo.Commands.UpdateBasicInfo;

public sealed class UpdateBasicInfoCommandHandler(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time)
    : FacilityPanelHandlerBase(db, user, time), IRequestHandler<UpdateBasicInfoCommand, FacilityBaseMessageResponse<BasicInfoDto>>
{
    public async Task<FacilityBaseMessageResponse<BasicInfoDto>> Handle(UpdateBasicInfoCommand request, CancellationToken ct)
    {
        var settings = await SettingsAsync(request.SchemeId, ct);
        settings.EnsureRowVersion(request.RowVersion);
        settings.Update(
            request.ContractTypes, request.QardHasanRate, request.MurabahaRates, request.RepaymentTermsMonths,
            request.SalaryFromSepahMultiplierYes, request.SalaryFromSepahMultiplierNo, request.ContractDurationMonths,
            request.GraceMonthsAfterExpiry, request.MaxPlansPerCompany, request.PersonnelIntroductionDelayMonths,
            request.WaitingPeriodDays, request.DigitalApprovalEnabled,
            request.UsableTable?.Select(u => new UsablePercentRow(u.TermMonths, u.ContractType, u.Rate, u.UsablePercent)).ToList(), Me, Now);
        await Db.SaveChangesAsync(ct);
        return Ok(settings.ToDto());
    }
}
