#nullable enable
using OmidBank.Common.Authorization;
using IdentityService.Domain.Services.UserManagementPanel;

namespace Admin.Api.Controllers;

/// <summary>دسترسی کاربر جاری برای فرانت: کدام تب‌ها و دکمه‌ها نمایش داده شوند (معیار پذیرش ۱).</summary>
[ApiController]
[Route("Panel")]
public sealed class PanelAccessController : ControllerBase
{
    [HttpGet("Profile")]
    [HttpGet("Me")]
    public async Task<IActionResult> Me([FromServices] IPanelAccessQueryRepository repository,
        [FromServices] IPanelAccessProvider provider, [FromServices] OmidBank.Common.Cache.IRedisCacheManager cache)
    {
        var access = await PanelAccessHttpContext.LoadAsync(HttpContext);
        if (access is null)
            return StatusCode(StatusCodes.Status401Unauthorized, new { isSuccess = false, statusCode = 401, message = RequirePermissionAttribute.UnauthorizedMessage, data = (object?)null });

        var user = await repository.GetActivePanelUserAsync(access.PanelUserId, HttpContext.RequestAborted);
        return Ok(new
        {
            isSuccess = true,
            statusCode = 200,
            data = new
            {
                access.PanelUserId, access.UserName, access.FullName, access.UserCode, access.BranchCode, access.BranchName,
                scopeType = (byte)access.ScopeType, access.ScopeId,
                keys = access.Keys.OrderBy(k => k),
                mustChangePassword = user?.MustChangePassword ?? false,
                totpEnabled = user?.TotpEnabled ?? false, // پنتست WSTG-AUTH-06
                totpPending = IdentityService.Application.Handler.Admin.TotpLoginHandler.IsPending(cache, provider.ReadToken(HttpContext)), // true ← صفحهٔ کد ۶ رقمی
            },
        });
    }

    /// <summary>
    /// فقط محیط تست: فهرست نام کاربری همهٔ کاربران پنل با نقش، شعبه و شرکت (برای انتخاب کاربر هنگام تست).
    /// در Production همیشه 404؛ رمز و اطلاعات حساس برنمی‌گردد.
    /// </summary>
    [HttpGet("TestUsers")]
    public async Task<IActionResult> TestUsers(
        [FromServices] IWebHostEnvironment environment,
        [FromServices] IPanelAccessQueryRepository repository,
        CancellationToken cancellationToken)
    {
        if (environment.IsProduction())
            return NotFound();

        var users = await repository.GetPanelUsersForTestAsync(cancellationToken);
        return Ok(new
        {
            isSuccess = true,
            statusCode = 200,
            data = users.Select(u => new
            {
                u.PanelUserId, u.UserName, u.FullName, u.IsActive, u.UserCode,
                u.BranchCode, u.BranchName, u.CompanyId, u.Roles,
            }),
        });
    }
}
