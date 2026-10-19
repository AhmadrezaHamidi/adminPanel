#nullable enable
using System.Security.Cryptography;
using System.Text;
using IdentityService.Common.Authorization;

namespace Admin.Api.Controllers;

/// <summary>
/// Facility ← Identity: توکن کاربر پنل را به کاربر و مجوزها تبدیل می‌کند (Facility خودش مجوز را نمی‌داند).
/// فقط با هدر X-Api-Key برابر تنظیم «InternalApi:Key»؛ بدون تنظیم بسته است.
/// قالب پاسخ همان است که FacilityService.Api/Authorization/IdentityAuthorizationClient.cs می‌خواند.
/// </summary>
[ApiController]
[Route("Internal/Authorization")]
public sealed class InternalAuthorizationController(IPanelAccessProvider provider, IConfiguration configuration) : ControllerBase
{
    public sealed record ResolveRequest(string? Token);

    [HttpPost("Resolve")]
    public async Task<IActionResult> Resolve([FromBody] ResolveRequest request, CancellationToken cancellationToken)
    {
        if (!HasValidKey())
            return StatusCode(StatusCodes.Status401Unauthorized, new { isSuccess = false, statusCode = 401, message = "کلید داخلی نامعتبر است.", data = (object?)null });

        var access = string.IsNullOrWhiteSpace(request.Token) ? null : await provider.GetByTokenAsync(request.Token, cancellationToken);
        if (access is null)
            return Ok(new { isSuccess = false, statusCode = 401, message = "توکن نامعتبر است یا نشست منقضی شده.", data = (object?)null });

        var grants = access.Keys.OrderBy(k => k).Select(k => new
        {
            key = k,
            effect = 1,                       // Allow
            scopeType = (byte)access.ScopeType,
            scopeId = access.ScopeId,
        });
        return Ok(new
        {
            isSuccess = true,
            statusCode = 200,
            message = "عملیات با موفقیت انجام شد.",
            data = new
            {
                panelUserId = access.PanelUserId,
                userName = access.UserName,
                fullName = access.FullName,
                userCode = access.UserCode,
                branchCode = access.BranchCode,
                branchName = access.BranchName,
                permissionVersion = 0,
                grants,
            },
        });
    }

    private bool HasValidKey()
    {
        var expected = configuration["InternalApi:Key"];
        var given = Request.Headers["X-Api-Key"].ToString();
        return !string.IsNullOrEmpty(expected) &&
               CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(expected));
    }
}
