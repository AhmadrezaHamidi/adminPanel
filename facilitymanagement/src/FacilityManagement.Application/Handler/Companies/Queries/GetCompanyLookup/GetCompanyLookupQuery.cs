using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Companies.Queries.GetCompanyLookup;

/// <summary>Dropdown «انتخاب شرکت» در همهٔ تب‌ها؛ فقط شرکت‌های دامنهٔ کاربر (فیلد ۲۲۴ و ۲۵۰).</summary>
public sealed record GetCompanyLookupQuery(string? Term, bool ActiveOnly = true)
    : BaseQuery<BaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>>;

// ── میانگین موجودی حساب جاری (US-B4) و مستندات (US-B5) ──
