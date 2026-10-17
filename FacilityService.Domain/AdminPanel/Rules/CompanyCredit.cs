namespace FacilityService.Domain.Rules;

public sealed record CompanyCredit(
    DateOnly BaseDate, EligibilityBanner Banner, long MonthRemainingCredit, long TotalAverageBase, long? CurrentMonthAverage,
    IReadOnlyList<PlanCredit> Plans);
