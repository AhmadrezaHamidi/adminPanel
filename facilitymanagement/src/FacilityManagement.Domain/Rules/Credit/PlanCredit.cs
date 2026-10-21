namespace FacilityManagement.Domain.Rules;

public sealed record PlanCredit(
    SchemePlanEntity Plan, long ShareOfAverage, long CreatedCredit, long Allocated, long RemainingThisMonth);
