using Swashbuckle.AspNetCore.Annotations;

namespace Admin.Api.Controllers.V2.Lookups;

/// <summary>فهرست‌های ثابت پنل؛ به هیچ تبی وابسته نیست.</summary>
[Route("Lookups")]
[ApiVersion("2")]
[SwaggerTag("فهرست‌های ثابت")]
public class LookupsController : BaseFacilityAdminApi
{
    /// <summary>
    /// عنوان همهٔ enumها. کلیدی لازم ندارد چون چیزی از دادهٔ شرکت‌ها نمی‌گوید — ولی
    /// [RequireFacilityPermission] بدون کلید هست، پس نشست معتبر لازم است و مسیر
    /// از قاعدهٔ «هر مسیر باید تعیین تکلیف شده باشد» بیرون نمی‌افتد.
    /// </summary>
    [HttpGet("Enums")]
    [RequireFacilityPermission]
    [SwaggerOperation(OperationId = "Lookups_Enums", Summary = "عنوان همهٔ enumها",
        Description = "فرانت یک بار می‌خواند و کش می‌کند؛ عنوان وضعیت‌ها را در کد خودش تکرار نمی‌کند.")]
    [SwaggerResponse(200, null, typeof(BaseMessageResponse<EnumCatalogDto>))]
    public async Task<IActionResult> Enums(CancellationToken ct) => BaseResult(await _mediator.Send(new GetEnumCatalogQuery(), ct));
}
