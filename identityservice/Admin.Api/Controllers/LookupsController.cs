using Admin.Api.Presentation.Attributes;
using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using OmidBank.Common.Attribute;
using OmidBank.Common.Base.Shared;
using Swashbuckle.AspNetCore.Annotations;

namespace Admin.Api.Controllers.V2.UserManagement;

/// <summary>داده‌های Dropdown فرم کاربر.</summary>
[Route("Lookups")]
[ApiVersion("2")]
[Produces("application/json")]
[AuthenticationUserAdminByCookie]   // ⚠ اگر این Attribute روی کلاس مجاز نیست (خطای CS0592)، آن را بالای هر متد بگذار
[RequirePermission(AdminPermissionKeys.UsersWrite, AdminPermissionKeys.UsersAssign)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[SwaggerTag("مدیریت کاربران — Lookup")]
public class LookupsController : BaseIdentityApplicationApi
{
    [HttpGet("Roles")]
    [SwaggerOperation(OperationId = "Lookups_Roles", Summary = "نقش‌ها/گروه‌های فعال",
        Description = "همراه AllowedScopeType تا فرم بداند برای هر نقش شعبه بخواهد یا شرکت.")]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<IReadOnlyList<RoleLookupDto>>))]
    public async Task<IActionResult> Roles([FromQuery] GetRoleLookupQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query, ct));

    [HttpGet("Branches")]
    [SwaggerOperation(OperationId = "Lookups_Branches", Summary = "جستجوی شعب",
        Description = "⚠ منبع داده هنوز مشخص نیست (تصمیم D6).")]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<IReadOnlyList<LookupItemDto>>))]
    public async Task<IActionResult> Branches([FromQuery] GetBranchLookupQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query, ct));

    [HttpGet("Companies")]
    [SwaggerOperation(OperationId = "Lookups_Companies", Summary = "جستجوی شرکت‌ها",
        Description = "از سرویس Facility؛ برای انتساب نقش مدیر شرکت و منابع انسانی.")]
    [SwaggerResponse(StatusCodes.Status200OK, null, typeof(BaseMessageResponse<IReadOnlyList<LookupItemDto>>))]
    public async Task<IActionResult> Companies([FromQuery] GetCompanyLookupQuery query, CancellationToken ct)
        => BaseResult(await _mediator.Send(query, ct));
}
