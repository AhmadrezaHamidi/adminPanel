using FacilityService.Application.AdminPanel.Contracts.BasicInfo;
using FacilityService.Application.AdminPanel.Data;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.AdminPanel.Handlers;

/// <summary>تب «اطلاعات پایه طرح» — US-A2. مجوز Endpoint را [RequireFacilityPermission] چک کرده؛ اینجا فقط قواعد.</summary>
public sealed class BasicInfoHandlers(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time)
    : FacilityPanelHandlerBase(db, user, time),
      IRequestHandler<GetSchemesQuery, FacilityBaseMessageResponse<IReadOnlyList<SchemeDto>>>,
      IRequestHandler<GetBasicInfoQuery, FacilityBaseMessageResponse<BasicInfoDto>>,
      IRequestHandler<UpdateBasicInfoCommand, FacilityBaseMessageResponse<BasicInfoDto>>,
      IRequestHandler<GetPlansQuery, FacilityBaseMessageResponse<IReadOnlyList<PlanDto>>>,
      IRequestHandler<GetReasonsQuery, FacilityBaseMessageResponse<IReadOnlyList<ReasonDto>>>,
      IRequestHandler<CreateReasonCommand, FacilityBaseMessageResponse<ReasonDto>>,
      IRequestHandler<UpdateReasonCommand, FacilityBaseMessageResponse<ReasonDto>>,
      IRequestHandler<DeleteReasonCommand, FacilityBaseMessageResponse<bool>>
{
    public async Task<FacilityBaseMessageResponse<IReadOnlyList<SchemeDto>>> Handle(GetSchemesQuery request, CancellationToken ct) =>
        Ok<IReadOnlyList<SchemeDto>>(await Db.Schemes.OrderBy(s => s.Id).Select(s => new SchemeDto(s.Id, s.Code, s.Title, s.IsActive)).ToListAsync(ct));

    public async Task<FacilityBaseMessageResponse<BasicInfoDto>> Handle(GetBasicInfoQuery request, CancellationToken ct) =>
        Ok((await SettingsAsync(request.SchemeId, ct)).ToDto());

    public async Task<FacilityBaseMessageResponse<BasicInfoDto>> Handle(UpdateBasicInfoCommand request, CancellationToken ct)
    {
        var settings = await SettingsAsync(request.SchemeId, ct);
        settings.EnsureRowVersion(request.RowVersion);
        var before = new { settings.MaxPlansPerCompany, settings.QardHasanRate, settings.ContractDurationMonths, Plans = settings.Plans.Count(p => p.IsActive) };
        settings.Update(
            request.ContractTypes, request.QardHasanRate, request.MurabahaRates, request.RepaymentTermsMonths,
            request.SalaryFromSepahMultiplierYes, request.SalaryFromSepahMultiplierNo, request.ContractDurationMonths,
            request.GraceMonthsAfterExpiry, request.MaxPlansPerCompany, request.PersonnelIntroductionDelayMonths,
            request.WaitingPeriodDays, request.DigitalApprovalEnabled,
            request.UsableTable?.Select(u => new UsablePercentRow(u.TermMonths, u.ContractType, u.Rate, u.UsablePercent)).ToList());
        var scheme = await Db.Schemes.FirstAsync(s => s.Id == request.SchemeId, ct);
        Log(ChangeLogCategory.Company, "ویرایش اطلاعات پایه", $"تنظیمات طرح {scheme.Title}", null, before,
            new { settings.MaxPlansPerCompany, settings.QardHasanRate, settings.ContractDurationMonths, Plans = settings.Plans.Count(p => p.IsActive) });
        await Db.SaveChangesAsync(ct);
        return Ok(settings.ToDto());
    }

    public async Task<FacilityBaseMessageResponse<IReadOnlyList<PlanDto>>> Handle(GetPlansQuery request, CancellationToken ct)
    {
        var settings = await SettingsAsync(request.SchemeId, ct);
        return Ok<IReadOnlyList<PlanDto>>(settings.Plans.Where(p => p.IsActive)
            .OrderBy(p => p.ContractType).ThenBy(p => p.TermMonths).ThenBy(p => p.Rate).Select(p => p.ToDto()).ToList());
    }

    public async Task<FacilityBaseMessageResponse<IReadOnlyList<ReasonDto>>> Handle(GetReasonsQuery request, CancellationToken ct)
    {
        // فهرست غیرفعال‌ها فقط برای کسی که اطلاعات پایه را ویرایش می‌کند
        var includeInactive = request.IncludeInactive && Permissions.HasAnywhere(FacilityPermissionKeys.BasicInfoEdit);
        return Ok<IReadOnlyList<ReasonDto>>(await Db.Reasons
            .Where(r => r.Type == request.Type && (includeInactive || r.IsActive))
            .OrderBy(r => r.SortOrder).ThenBy(r => r.Id)
            .Select(r => new ReasonDto(r.Id, r.Type, r.Title, r.IsActive, r.SortOrder)).ToListAsync(ct));
    }

    public async Task<FacilityBaseMessageResponse<ReasonDto>> Handle(CreateReasonCommand request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Type)) throw Invalid("نوع فهرست نامعتبر است.");
        var title = request.Title.Trim();
        if (await Db.Reasons.AnyAsync(r => r.Type == request.Type && r.IsActive && r.Title == title, ct))
            throw Invalid("این عنوان در فهرست وجود دارد.");
        var order = await Db.Reasons.Where(r => r.Type == request.Type).Select(r => (int?)r.SortOrder).MaxAsync(ct) ?? -1;
        var reason = new Reason(request.Type, title, order + 1);
        Db.Reasons.Add(reason);
        Log(ChangeLogCategory.Company, "افزودن به فهرست اطلاعات پایه", title, null);
        await Db.SaveChangesAsync(ct);
        return Ok(reason.ToDto());
    }

    public async Task<FacilityBaseMessageResponse<ReasonDto>> Handle(UpdateReasonCommand request, CancellationToken ct)
    {
        var reason = await Db.Reasons.FirstOrDefaultAsync(r => r.Id == request.Id, ct) ?? throw FacilityDomainException.NotFound("مورد یافت نشد.");
        var before = reason.Title;
        reason.Update(request.Title, request.IsActive, request.SortOrder);
        Log(ChangeLogCategory.Company, "ویرایش فهرست اطلاعات پایه", reason.Title, null, new { title = before }, new { title = reason.Title, reason.IsActive });
        await Db.SaveChangesAsync(ct);
        return Ok(reason.ToDto());
    }

    public async Task<FacilityBaseMessageResponse<bool>> Handle(DeleteReasonCommand request, CancellationToken ct)
    {
        var reason = await Db.Reasons.FirstOrDefaultAsync(r => r.Id == request.Id, ct) ?? throw FacilityDomainException.NotFound("مورد یافت نشد.");
        reason.Deactivate();
        Log(ChangeLogCategory.Company, "حذف از فهرست اطلاعات پایه", reason.Title, null);
        await Db.SaveChangesAsync(ct);
        return Ok(true);
    }
}
