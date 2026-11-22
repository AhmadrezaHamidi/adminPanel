#nullable enable
using System.Security.Cryptography;
using System.Text;
using OmidBank.Common.Authorization;

namespace Admin.Api.Controllers;

/// <summary>
/// Facility ← Identity: توکن کاربر پنل را به کاربر و مجوزها تبدیل می‌کند (Facility خودش مجوز را نمی‌داند).
/// فقط با هدر X-Api-Key برابر تنظیم «InternalApi:Key»؛ بدون تنظیم بسته است (جز Development که چک کلید رد می‌شود).
/// قالب پاسخ همان است که FacilityManagement.Api/Authorization/IdentityAuthorizationClient.cs می‌خواند:
///   کلید داخلی غلط/تنظیم‌نشده ← HTTP 401؛ توکن نامعتبر ← HTTP 200 با isSuccess=false و statusCode=401 در بدنه
///   (Facility بدنه را می‌خواند؛ بدون تغییر هم‌زمان Facility عوض نشود).
/// permissionVersion = هش پایدار کلیدها + دامنه؛ با هر تغییر دسترسی کاربر عوض می‌شود.
/// </summary>
[ApiController]
[Route("Internal/Authorization")]
[ApiVersion("2")]
public sealed class InternalAuthorizationController(
    IPanelAccessProvider provider,
    IConfiguration configuration,
    IWebHostEnvironment env,
    ILogger<InternalAuthorizationController> logger) : ControllerBase
{
    public sealed record ResolveRequest(string? Token);

    [HttpPost("Resolve")]
    public async Task<IActionResult> Resolve([FromBody] ResolveRequest request, CancellationToken cancellationToken)
    {
        // فقط Development: اگر کلید تنظیم نشده باشد، چک کلید رد می‌شود تا Facility لوکال بدون secret کار کند
        var skipKeyCheck = env.IsDevelopment() && string.IsNullOrEmpty(configuration["InternalApi:Key"]);
        if (skipKeyCheck)
            logger.LogWarning("InternalApi:Key is not configured; Development only: Internal/Authorization/Resolve skips the key check");
        else if (string.IsNullOrEmpty(configuration["InternalApi:Key"]))
        {
            // مقدار فقط از متغیر محیطی/مخزن secret (InternalApi__Key)؛ در appsettings قرار نمی‌گیرد
            logger.LogError("InternalApi:Key is not configured; Internal/Authorization/Resolve is closed (Facility gets 401)");
            return StatusCode(StatusCodes.Status401Unauthorized, new { isSuccess = false, statusCode = 401, message = "کلید داخلی تنظیم نشده است.", data = (object?)null });
        }
        else if (!HasValidKey())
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
                permissionVersion = PermissionVersion(access),
                grants,
            },
        });
    }

    /// <summary>عدد مثبت پایدار از کلیدهای مرتب + نوع و شناسهٔ دامنه (SHA-256، چهار بایت اول).</summary>
    private static int PermissionVersion(PanelAccess access)
    {
        var text = string.Join("|", access.Keys.Select(k => k.ToLowerInvariant()).OrderBy(k => k, StringComparer.Ordinal))
                   + "#" + (byte)access.ScopeType + ":" + access.ScopeId;
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return BitConverter.ToInt32(hash, 0) & int.MaxValue;
    }

    private bool HasValidKey()
    {
        var expected = configuration["InternalApi:Key"];
        var given = Request.Headers["X-Api-Key"].ToString();
        return !string.IsNullOrEmpty(expected) &&
               CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(expected));
    }
}
