using System.ComponentModel.DataAnnotations;

namespace FacilityManagement.Contracts.Dashboard.ReadModels;

public sealed record RequestStatusChartDto(int Approved, int Pending, int Rejected);
