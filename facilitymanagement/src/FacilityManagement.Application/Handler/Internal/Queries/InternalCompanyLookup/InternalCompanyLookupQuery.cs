using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Internal.Queries.InternalCompanyLookup;

/// <summary>
/// سرویس‌به‌سرویس (Identity ← Facility): Lookup شرکت‌ها برای انتساب نقش مدیر شرکت و منابع انسانی.
/// Identity این را از FacilityCompanyDirectory با هدر X-Api-Key صدا می‌زند. بدون دامنهٔ کاربر (همهٔ شرکت‌ها).
/// </summary>
public sealed record InternalCompanyLookupQuery(string? Term)
    : BaseQuery<BaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>>;
