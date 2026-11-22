using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace FacilityManagement.Services.Services;

/// <summary>
/// Facility ← Identity: توکن کاربر پنل را با POST Internal/Authorization/Resolve (هدر X-Api-Key) به PanelAccess تبدیل می‌کند.
/// نتیجه چند ثانیه با هش توکن کش می‌شود؛ پس تغییر دسترسی حداکثر با همین تأخیر در Facility اثر می‌کند.
/// Identity در دسترس نباشد ← HttpRequestException بالا می‌رود (بسته، fail-closed) و FacilityErrorHandling آن را 503 می‌کند.
/// ثبت: FacilityManagementServicesRegistration.AddIdentityAuthorization.
/// </summary>
public sealed class IdentityAuthorizationService : IIdentityAuthorizationService
{
    public const string HttpClientName = "Identity";

    /// <summary>
    /// مدت کش نتیجهٔ Resolve اگر «Identity:AccessCacheSeconds» تنظیم نشده باشد.
    /// ⚠ با نیاز «خروج فوری» (معیار ۶) هماهنگ کن؛ ۳۰ ثانیه یعنی تا ۳۰ ثانیه تأخیر.
    /// </summary>
    public const int DefaultCacheSeconds = 30;

    private static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _configuration;
    private readonly ILogger<IdentityAuthorizationService> _logger;
    private readonly IHttpContextAccessor? _httpContextAccessor;

    public IdentityAuthorizationService(HttpClient http, IMemoryCache cache, IConfiguration configuration, ILogger<IdentityAuthorizationService> logger,
        IHttpContextAccessor? httpContextAccessor = null)
    {
        _http = http;
        _cache = cache;
        _configuration = configuration;
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    /// <summary>توکن JWT فقط از هدر Authorization: Bearer خوانده می‌شود (کوکی خوانده نمی‌شود).</summary>
    public string? ReadToken(HttpContext httpContext)
    {
        var header = httpContext.Request.Headers.Authorization.ToString();
        return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header.Substring(7).Trim() : null;
    }

    public async Task<PanelAccess?> GetByTokenAsync(string token, CancellationToken cancellationToken)
    {
        // پنتست WSTG-SESS-07: User-Agent ِ مرورگر به Identity می‌رود و در کلید کش هم هست (توکن از دستگاه دیگر، از کش رد نشود)
        var userAgent = _httpContextAccessor?.HttpContext?.Request.Headers.UserAgent.ToString() ?? "";
        var key = "facility:panel-session:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token + "\n" + userAgent)));
        if (_cache.TryGetValue(key, out PanelAccess? cached))
            return cached;
        var cacheDuration = TimeSpan.FromSeconds(_configuration.GetValue<int?>("Identity:AccessCacheSeconds") ?? DefaultCacheSeconds);

        HttpResponseMessage response;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "Internal/Authorization/Resolve")
            {
                Content = JsonContent.Create(new { token }, options: Json)
            };
            if (!string.IsNullOrEmpty(userAgent))
                request.Headers.TryAddWithoutValidation("X-Client-User-Agent", userAgent);
            response = await _http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            // Identity در دسترس نیست ← بسته (fail-closed)؛ کش نمی‌شود.
            _logger.LogError(ex, "Identity authorization service is unreachable");
            throw;
        }

        if ((int)response.StatusCode >= 500)
        {
            // خطای داخلی خود Identity (Redis، دیتابیس، …) — توکن کاربر مشکلی ندارد؛ کش نمی‌شود و فیلتر 503 برمی‌گرداند.
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            var requestId = response.Headers.TryGetValues("LogRequestId", out var ids) ? ids.FirstOrDefault() : null;
            _logger.LogError("Identity Resolve failed with {StatusCode} (Identity LogRequestId {RequestId}): {Body}",
                (int)response.StatusCode, requestId, errorBody.Length > 2000 ? errorBody.Substring(0, 2000) : errorBody);
            throw new HttpRequestException($"Identity Resolve returned {(int)response.StatusCode}", null, response.StatusCode);
        }

        if (!response.IsSuccessStatusCode)
        {
            // 401/403 از خود Resolve یعنی X-Api-Key («InternalApi:Key») دو سرویس یکی نیست، نه توکن کاربر.
            if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
                _logger.LogError("Identity rejected the internal API key ({StatusCode}); check InternalApi:Key on both services", (int)response.StatusCode);
            else
                // مثلاً 400 «UnsupportedApiVersion» وقتی x-api-version با [ApiVersion] ِ InternalAuthorizationController یکی نیست، یا 404 آدرس غلط
                _logger.LogError("Identity Resolve returned {StatusCode} at {Url}: {Body}", (int)response.StatusCode,
                    response.RequestMessage?.RequestUri, await response.Content.ReadAsStringAsync(cancellationToken));
            _cache.Set(key, (PanelAccess?)null, cacheDuration);
            return null;
        }

        var body = await response.Content.ReadFromJsonAsync<ResolveSessionResponse>(Json, cancellationToken);
        if (body == null || !body.IsSuccess || body.Data == null)
        {
            // نشست نامعتبر از نگاه Identity: Redis نشست را ندارد، JWT نامعتبر، کاربر غیرفعال، بدون نقش فعال،
            // یا دامنهٔ بسته (نقش شعبه بدون BranchCode، نقش شرکت بدون CompanyId، شعبه و شرکت با هم) — علت در لاگ Identity
            _logger.LogWarning("Identity did not resolve the panel session: {Message}", body?.Message);
            _cache.Set(key, (PanelAccess?)null, cacheDuration);
            return null;
        }

        var access = ToAccess(body.Data);
        _logger.LogDebug("Panel user {UserId} resolved: scope {ScopeType} {ScopeId}, {KeyCount} keys",
            access.PanelUserId, access.ScopeType, access.ScopeId, access.Keys.Count);
        _cache.Set(key, access, cacheDuration);
        return access;
    }

    /// <summary>
    /// همان مدل Identity: کلیدهای Allow و یک دامنه برای همه (نوع و شناسهٔ دامنه از grantها؛ همه یکسان‌اند).
    /// اگر روزی grant با Deny بیاید، آن کلید حذف می‌شود (بسته‌تر، نه بازتر).
    /// </summary>
    private static PanelAccess ToAccess(ResolveSessionData d)
    {
        var denied = new HashSet<string>(d.Grants.Where(g => g.Effect != 1).Select(g => g.Key), StringComparer.OrdinalIgnoreCase);
        var keys = new HashSet<string>(d.Grants.Where(g => g.Effect == 1 && !denied.Contains(g.Key)).Select(g => g.Key), StringComparer.OrdinalIgnoreCase);
        var scope = d.Grants.FirstOrDefault(g => g.Effect == 1);
        var scopeType = scope == null ? PanelScopeType.Global : (PanelScopeType)scope.ScopeType;
        return new PanelAccess(d.PanelUserId, d.UserName, d.FullName, d.UserCode, d.BranchCode, d.BranchName,
            scopeType, scope?.ScopeId, keys);
    }
}

/// <summary>ثبت کلاینت Identity (مثل AddFacilityPanelAuthorization قبلی).</summary>
public static class FacilityManagementServicesRegistration
{
    /// <summary>
    /// تنظیمات: Identity:BaseUrl (آدرس Admin.Api ِ Identity)، InternalApi:Key (همان کلید دو طرف) و Identity:ApiVersion (پیش‌فرض 2؛ هدر x-api-version).
    /// IPanelAccessProvider = همین سرویس، تا [RequirePermission] و [RequireAnyPermission] کار کنند.
    /// </summary>
    public static IServiceCollection AddIdentityAuthorization(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddHttpClient<IIdentityAuthorizationService, IdentityAuthorizationService>(client =>
        {
            var baseUrl = configuration["Identity:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(baseUrl)) client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            var key = configuration["InternalApi:Key"];
            if (!string.IsNullOrWhiteSpace(key)) client.DefaultRequestHeaders.Add("X-Api-Key", key);
            // نسخهٔ API ِ Identity (InternalAuthorizationController با [ApiVersion("2")]؛ پیش‌فرض Identity 1.0 است)
            client.DefaultRequestHeaders.Add("x-api-version", configuration["Identity:ApiVersion"] ?? "2");
            // پیش‌فرض ۵ ثانیه؛ هنگام Debug ِ Identity (breakpoint) یا اولین اتصال کند دیتابیس آن، در Development بیشتر بگذار
            client.Timeout = TimeSpan.FromSeconds(configuration.GetValue<int?>("Identity:TimeoutSeconds") ?? 5);
        });
        services.AddScoped<IPanelAccessProvider>(sp => sp.GetRequiredService<IIdentityAuthorizationService>());
        return services;
    }
}
