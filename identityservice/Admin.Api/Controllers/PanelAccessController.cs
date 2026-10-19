#nullable enable
using IdentityService.Common.Authorization;

namespace Admin.Api.Controllers;

/// <summary>دسترسی کاربر جاری برای فرانت: کدام تب‌ها و دکمه‌ها نمایش داده شوند (معیار پذیرش ۱).</summary>
[ApiController]
[Route("Panel")]
public sealed class PanelAccessController : ControllerBase
{
    [HttpGet("Me")]
    public async Task<IActionResult> Me()
    {
        var access = await PanelAccessHttpContext.LoadAsync(HttpContext);
        if (access is null)
            return StatusCode(StatusCodes.Status401Unauthorized, new { isSuccess = false, statusCode = 401, message = "توکن نامعتبر است یا نشست منقضی شده.", data = (object?)null });

        return Ok(new
        {
            isSuccess = true,
            statusCode = 200,
            data = new
            {
                access.PanelUserId, access.UserName, access.FullName, access.UserCode, access.BranchCode, access.BranchName,
                scopeType = (byte)access.ScopeType, access.ScopeId,
                keys = access.Keys.OrderBy(k => k),
            },
        });
    }
}
