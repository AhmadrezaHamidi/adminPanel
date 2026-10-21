using System.ComponentModel.DataAnnotations;

namespace FacilityManagement.Contracts.Dashboard.ReadModels;

public sealed record PlanShareDto(int PlanId, string PlanTitle, int RequestCount);
