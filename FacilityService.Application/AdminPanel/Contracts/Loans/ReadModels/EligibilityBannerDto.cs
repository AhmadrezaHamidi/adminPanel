using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace FacilityService.Contracts.Loans.ReadModels;

public sealed record EligibilityBannerDto(EligibilityStatus Status, string Message, int? AllowedDayOfMonth);
