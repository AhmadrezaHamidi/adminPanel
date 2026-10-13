using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FacilityService.Contracts.Loans.ReadModels;

/// <param name="Banner">بنر رنگی بالای تب</param>
/// <param name="TotalAverageBase">مجموع میانگین مبنای محاسبهٔ اعتبار (آخرین میانگین‌های مثبت)</param>
public sealed record CompanyCreditDto(
    long CompanyId, DateOnly BaseDate, EligibilityBannerDto Banner,
    long MonthRemainingCredit, long TotalAverageBase, long? CurrentMonthAverage,
    IReadOnlyList<PlanCreditDto> Plans);
