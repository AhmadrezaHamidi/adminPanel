using System.ComponentModel.DataAnnotations;

namespace FacilityService.Contracts.Dashboard.ReadModels;

/// <param name="CreditVsAllocated">برای ادمین/دیجیتال به تفکیک شعبه (US-C3: نسبت درخواست به اعتبار تخصیصی شعب)، برای بقیه به تفکیک شرکت</param>
public sealed record DashboardDto(
    DashboardKpisDto Kpis,
    RequestStatusChartDto RequestStatus,
    IReadOnlyList<PlanShareDto> PlanShare,
    IReadOnlyList<CreditVsAllocatedDto> CreditVsAllocated,
    IReadOnlyList<ContractsByMonthDto> ContractsByMonth,
    IReadOnlyList<MonthlyAllocationDto> MonthlyAllocation,
    IReadOnlyList<RemovedCompanyDto> RemovedCompanies);
