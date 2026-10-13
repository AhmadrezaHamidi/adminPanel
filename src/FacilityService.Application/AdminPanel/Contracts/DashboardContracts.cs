using System.ComponentModel.DataAnnotations;
using FacilityService.Application.Common;

namespace FacilityService.Application.AdminPanel.Contracts.Dashboard;

// ══ تب «داشبورد مدیریتی» — US-C3، B9، D7 ══
// همهٔ اعداد در دامنهٔ کاربر: ادمین/دیجیتال کل، کاربر شعبه شعبهٔ خود، مدیر شرکت شرکت خود.

public sealed record GetDashboardQuery : FacilityBaseQuery<FacilityBaseMessageResponse<DashboardDto>>
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public long? CompanyId { get; init; }
    [StringLength(50)] public string? BranchCode { get; init; }
}

/// <param name="CreditVsAllocated">برای ادمین/دیجیتال به تفکیک شعبه (US-C3: نسبت درخواست به اعتبار تخصیصی شعب)، برای بقیه به تفکیک شرکت</param>
public sealed record DashboardDto(
    DashboardKpisDto Kpis,
    RequestStatusChartDto RequestStatus,
    IReadOnlyList<PlanShareDto> PlanShare,
    IReadOnlyList<CreditVsAllocatedDto> CreditVsAllocated,
    IReadOnlyList<ContractsByMonthDto> ContractsByMonth,
    IReadOnlyList<MonthlyAllocationDto> MonthlyAllocation,
    IReadOnlyList<RemovedCompanyDto> RemovedCompanies);

/// <summary>۴ KPI سند: شرکت فعال، کل درخواست‌ها، جمع تأییدشده، جمع در انتظار.</summary>
public sealed record DashboardKpisDto(int ActiveCompanies, int TotalRequests, long ApprovedAmount, long PendingAmount);

public sealed record RequestStatusChartDto(int Approved, int Pending, int Rejected);

public sealed record PlanShareDto(int PlanId, string PlanTitle, int RequestCount);

public sealed record CreditVsAllocatedDto(string GroupId, string GroupTitle, long CreatedCredit, long Allocated);

/// <param name="Month">ماه شمسی «۱۴۰۵/۰۷»</param>
public sealed record ContractsByMonthDto(string Month, int CompanyCount, IReadOnlyList<string> CompanyNames);

public sealed record MonthlyAllocationDto(long CompanyId, string CompanyName, IReadOnlyDictionary<string, long> AmountByMonth);

public sealed record RemovedCompanyDto(long CompanyId, string CompanyName, DateOnly RemovedAt, long? AverageBalance,
    long AllocatedTotal, int RequestCount, decimal ApprovalRate);

public enum CompanyRankingSort : byte { AverageBalance = 1, AllocatedAmount = 2, RequestCount = 3, PersonnelCount = 4 }

/// <summary>رتبه‌بندی شرکت‌ها. Month خالی = همهٔ ماه‌ها (تجمعی)؛ با ماه، ستون وام و تعداد درخواست فقط همان ماه.</summary>
public sealed record GetCompanyRankingQuery : FacilityBaseQuery<FacilityBaseMessageResponse<IReadOnlyList<CompanyRankingDto>>>
{
    [RegularExpression(@"^\d{4}/\d{2}$")] public string? Month { get; init; }
    public CompanyRankingSort SortBy { get; init; } = CompanyRankingSort.AverageBalance;
    [Range(1, 500)] public int Top { get; init; } = 50;
}

public sealed record CompanyRankingDto(int Rank, long CompanyId, string CompanyName, long? AverageBalance,
    long AllocatedAmount, int RequestCount, int PersonnelCount, string Status);

/// <summary>۵ دکمهٔ خروجی CSV (UTF-8 با BOM برای Excel)؛ فقط دادهٔ دامنهٔ کاربر.</summary>
public enum DashboardExport : byte { Companies = 1, Personnel = 2, LoanRequests = 3, MonthlyAverages = 4, RemovedCompanies = 5 }

public sealed record ExportDashboardQuery(DashboardExport Report) : FacilityBaseQuery<FacilityBaseMessageResponse<FileUpload>>;
