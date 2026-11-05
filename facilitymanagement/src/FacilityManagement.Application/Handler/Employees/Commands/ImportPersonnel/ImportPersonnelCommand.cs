using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Employees.Commands.ImportPersonnel;

/// <summary>US-E2 بارگذاری گروهی (فیلد ۲۴۰: xlsx, xls, csv تا ۱۰ مگابایت). جایگزین BulkUserImport/UploadExel.</summary>
public sealed record ImportPersonnelCommand : BaseCommand<BaseMessageResponse<PersonnelImportResultDto>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }
    [JsonIgnore, BindNever] public IFormFile? File { get; init; }
}
