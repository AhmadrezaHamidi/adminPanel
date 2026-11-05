using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Queries.GetSchemes;

/// <summary>طرح‌های کلان (نگین میثاق، شجره طیبه، هم‌پیمان، ...) — فیلد ۲۰۶. اول این انتخاب می‌شود.</summary>
public sealed record GetSchemesQuery : BaseQuery<BaseMessageResponse<IReadOnlyList<SchemeDto>>>;
