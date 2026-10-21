using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.Employees.Queries.GetPersonnelImportTemplate;

/// <summary>فایل نمونهٔ اکسل. ستون‌ها: نام و نام خانوادگی، کد ملی، موبایل، کد پرسنلی، تاریخ استخدام، اولویت تخصیص.</summary>
public sealed record GetPersonnelImportTemplateQuery : BaseQuery<BaseMessageResponse<FileLinkDto>>;
