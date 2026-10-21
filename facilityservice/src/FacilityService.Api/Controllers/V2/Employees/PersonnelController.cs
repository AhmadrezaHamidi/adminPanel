using System.ComponentModel.DataAnnotations;
using FacilityService.Api.Base;
using FacilityService.Api.Attributes;
using FacilityService.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Api.Controllers.V2.Employees;

/// <summary>تب «پرسنل شرکت». پرسنل چرخهٔ تأیید ندارد: هر فرد ثبت‌شده مستقیم فعال است.</summary>
[ApiVersion("2")]
[SwaggerTag("پرسنل شرکت")]
public class PersonnelController(ILogger<PersonnelController> logger) : FacilityPanelControllerBase(logger)
{
    [HttpGet("Companies/{companyId:long}/Personnel")]
    [RequireFacilityPermission(K.PersonnelView, K.LoansCreate)]
    [SwaggerOperation(OperationId = "Personnel_Search", Summary = "پرسنل یک شرکت",
        Description = "جستجو در نام، کد ملی، موبایل، کد پرسنلی + بازهٔ تاریخ استخدام. مرتب بر اساس اولویت. همهٔ پرسنل فعال شرکت؛ چرخهٔ تأیید ندارد.")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<FacilityPagedResponse<PersonnelListItemDto>>))]
    public async Task<IActionResult> Search(long companyId, [FromQuery] SearchPersonnelQuery query, CancellationToken ct)
        => HandleResult(await _mediator.Send(query with { CompanyId = companyId }, ct));

    [HttpGet("Personnel/{id:long}")]
    [RequireFacilityPermission(K.PersonnelView)]
    [SwaggerOperation(OperationId = "Personnel_Get", Summary = "جزئیات و تاریخچهٔ وضعیت (US-E3)")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<PersonnelDetailsDto>))]
    public async Task<IActionResult> Get(long id, CancellationToken ct) => HandleResult(await _mediator.Send(new GetPersonnelQuery(id), ct));

    [HttpPost("Companies/{companyId:long}/Personnel")]
    [RequireFacilityPermission(K.PersonnelCreate)]
    [SwaggerOperation(OperationId = "Personnel_Create", Summary = "افزودن پرسنل", Description = "مستقیم با وضعیت «فعال» ثبت می‌شود؛ تأیید مدیر شرکت ندارد.")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<PersonnelDetailsDto>))]
    public async Task<IActionResult> Create(long companyId, [FromBody] CreatePersonnelCommand command, CancellationToken ct)
        => HandleResult(await _mediator.Send(command with { CompanyId = companyId }, ct));

    [HttpPut("Personnel/{id:long}")]
    [RequireFacilityPermission(K.PersonnelEdit)]
    [SwaggerOperation(OperationId = "Personnel_Update", Summary = "ویرایش پرسنل",
        Description = "فرد استفاده‌شده در درخواست وام قفل است. ویرایش با rowVersion و قابل بازگردانی از گزارش تغییرات.")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<PersonnelDetailsDto>))]
    public async Task<IActionResult> Update(long id, [FromBody] UpdatePersonnelCommand command, CancellationToken ct)
        => HandleResult(await _mediator.Send(command with { Id = id }, ct));

    [HttpPost("Personnel/{id:long}/Delete")]
    [Consumes("multipart/form-data")]
    [RequireFacilityPermission(K.PersonnelDelete)]
    [SwaggerOperation(OperationId = "Personnel_Delete", Summary = "حذف پرسنل", Description = "توضیح (۵ تا ۵۰۰ حرف) و فایل (file: pdf/jpg/jpeg/png تا ۵ مگابایت) هر دو الزامی. POST چون فایل دارد.")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<bool>))]
    public async Task<IActionResult> Delete(long id, [FromForm] DeletePersonnelCommand command, [Required] IFormFile file, CancellationToken ct)
        => HandleResult(await _mediator.Send(command with { Id = id, File = file }, ct));

    [HttpGet("Personnel/Import/Template")]
    [RequireFacilityPermission(K.PersonnelUpload)]
    [SwaggerOperation(OperationId = "Personnel_ImportTemplate", Summary = "لینک دانلود نمونه فایل اکسل (xlsx)")]
    [SwaggerResponse(200, "لینک موقت دانلود (۵ دقیقه)", typeof(FacilityBaseMessageResponse<FileLinkDto>))]
    public async Task<IActionResult> Template(CancellationToken ct) => HandleResult(await _mediator.Send(new GetPersonnelImportTemplateQuery(), ct));

    [HttpPost("Companies/{companyId:long}/Personnel/Import")]
    [Consumes("multipart/form-data")]
    [RequireFacilityPermission(K.PersonnelUpload)]
    [SwaggerOperation(OperationId = "Personnel_Import", Summary = "بارگذاری گروهی (US-E2)", Description = "xlsx, xls, csv تا ۱۰ مگابایت، حداکثر ۵۰۰۰ ردیف. همه یا هیچ: اگر حتی یک ردیف خطا داشته باشد کل فایل رد می‌شود، هیچ فردی ثبت نمی‌شود " +
                      "و پاسخ 422 با فهرست خطای همهٔ ردیف‌ها برمی‌گردد. فایل سالم: همهٔ افراد مستقیم «فعال» ثبت می‌شوند (چرخهٔ تأیید ندارد).")]
    [SwaggerResponse(200, "همهٔ ردیف‌ها ثبت شد", typeof(FacilityBaseMessageResponse<PersonnelImportResultDto>))]
    [SwaggerResponse(422, "فایل رد شد؛ errors خطای هر ردیف", typeof(FacilityBaseMessageResponse<PersonnelImportResultDto>))]
    public async Task<IActionResult> Import(long companyId, [Required] IFormFile file, CancellationToken ct)
        => HandleResult(await _mediator.Send(new ImportPersonnelCommand { CompanyId = companyId, File = file }, ct));

    [HttpGet("Personnel/Import/{batchId:long}")]
    [RequireFacilityPermission(K.PersonnelUpload)]
    [SwaggerOperation(OperationId = "Personnel_ImportResult", Summary = "نتیجهٔ یک بارگذاری")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<PersonnelImportResultDto>))]
    public async Task<IActionResult> ImportResult(long batchId, CancellationToken ct) => HandleResult(await _mediator.Send(new GetPersonnelImportQuery(batchId), ct));
}
