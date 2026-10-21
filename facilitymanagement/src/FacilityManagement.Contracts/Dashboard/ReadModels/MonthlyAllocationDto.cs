using System.ComponentModel.DataAnnotations;

namespace FacilityManagement.Contracts.Dashboard.ReadModels;

public sealed record MonthlyAllocationDto(long CompanyId, string CompanyName, IReadOnlyDictionary<string, long> AmountByMonth);
