using System.ComponentModel.DataAnnotations;

namespace FacilityManagement.Contracts.Dashboard.ReadModels;

public sealed record CompanyRankingDto(int Rank, long CompanyId, string CompanyName, long? AverageBalance,
    long AllocatedAmount, int RequestCount, int PersonnelCount, string Status);
