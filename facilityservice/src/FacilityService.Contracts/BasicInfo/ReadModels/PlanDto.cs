using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FacilityService.Contracts.BasicInfo.ReadModels;

public sealed record PlanDto(int Id, ContractType ContractType, decimal Rate, int TermMonths, decimal UsablePercent, string Title);

// ── فهرست‌های داینامیک (دلایل لغو، رد، عدم اعطای غیرحضوری، نوع مستند) ──
