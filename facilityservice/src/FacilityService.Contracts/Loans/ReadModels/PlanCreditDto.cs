using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FacilityService.Contracts.Loans.ReadModels;

/// <summary>ستون‌های جدول نمونه: نوع تسهیلات، نرخ، مدت، سهم از میانگین، درصد قابل‌استفاده، اعتبار ایجادشده، تخصیص‌یافته، مانده.</summary>
public sealed record PlanCreditDto(
    int PlanId, string Title, string ContractType, decimal Rate, int TermMonths,
    long ShareOfAverage, decimal UsablePercent, long CreatedCredit, long Allocated, long RemainingThisMonth);
