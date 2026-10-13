using System.ComponentModel.DataAnnotations;
using FacilityService.Application.Common;

namespace FacilityService.Application.AdminPanel.Contracts.Internal;

/// <summary>
/// سرویس‌به‌سرویس (Identity ← Facility): Lookup شرکت‌ها برای انتساب نقش مدیر شرکت و منابع انسانی.
/// Identity این را از FacilityCompanyDirectory با هدر X-Api-Key صدا می‌زند. بدون دامنهٔ کاربر (همهٔ شرکت‌ها).
/// </summary>
public sealed record InternalCompanyLookupQuery([property: StringLength(50)] string? Term)
    : FacilityBaseQuery<FacilityBaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>>;
