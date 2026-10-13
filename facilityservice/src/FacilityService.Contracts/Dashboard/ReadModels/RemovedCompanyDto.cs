using System.ComponentModel.DataAnnotations;

namespace FacilityService.Contracts.Dashboard.ReadModels;

public sealed record RemovedCompanyDto(long CompanyId, string CompanyName, DateOnly RemovedAt, long? AverageBalance,
    long AllocatedTotal, int RequestCount, decimal ApprovalRate);
