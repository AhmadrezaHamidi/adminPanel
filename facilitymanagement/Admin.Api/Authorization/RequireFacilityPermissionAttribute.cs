using FacilityManagement.Application.Authorization;
using FacilityManagement.Application.Handler.Shared;
using Microsoft.AspNetCore.Mvc.Filters;
using static OmidBank.Common.Enums;

namespace Admin.Api.Authorization;

/// <summary>
/// [RequireFacilityPermission(K.X, K.Y, ...)]: کاربر پنل باید حداقل یکی از کلیدها را (در دامنهٔ خودش) داشته باشد؛
/// بدون کلید یعنی فقط نشست معتبر لازم است. چک دقیق روی منبع (شرکت/شعبه) در Handler با CanOn(...)
/// و فیلتر لیست‌ها با ScopeFor(...).Apply(...) انجام می‌شود.
///
/// توکن: کوکی پنل («token» یا FacilityPanel:TokenCookieName) یا هدر Authorization: Bearer — همان توکن Identity.
/// تبدیل توکن به کاربر و کلیدها: IPanelAccessProvider (FacilityManagement.Common.Authorization) = IdentityAuthorizationService
/// که Identity را با POST Internal/Authorization/Resolve و هدر X-Api-Key صدا می‌زند.
///
/// FacilityPanel:BypassPermissions = true ← بدون Identity، کاربر سراسری با همهٔ کلیدها (فقط توسعه/تست؛ در Production نادیده گرفته می‌شود).
/// </summary>
public sealed class RequireFacilityPermissionAttribute : TypeFilterAttribute
{
    public RequireFacilityPermissionAttribute(params string[] anyOfKeys) : base(typeof(FacilityPermissionFilter))
    {
        Arguments = new object[] { anyOfKeys };
    }
}

public sealed class FacilityPermissionFilter : IAsyncAuthorizationFilter
{
    private readonly string[] _anyOfKeys;
    private readonly IPanelAccessProvider _provider;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FacilityPermissionFilter> _logger;

    public FacilityPermissionFilter(string[] anyOfKeys, IPanelAccessProvider provider, IConfiguration configuration,
        IWebHostEnvironment environment, ILogger<FacilityPermissionFilter> logger)
    {
        _anyOfKeys = anyOfKeys;
        _provider = provider;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var http = context.HttpContext;

        if (FacilityCurrentUserAccessor.BypassEnabled(_configuration, _environment))
        {
            http.Items[FacilityCurrentUserAccessor.HttpContextKey] = FacilityCurrentUserAccessor.BypassUser;
            return;
        }

        var token = _provider.ReadToken(http);
        if (string.IsNullOrEmpty(token))
        {
            context.Result = Error(StatusCodes.Status401Unauthorized, EResponseStatusCode.UnAuthorized, "نشست نامعتبر است؛ دوباره وارد شوید.");
            return;
        }

        PanelAccess? access;
        try
        {
            access = await _provider.GetByTokenAsync(token, http.RequestAborted);
        }
        catch (Exception ex) when ((ex is HttpRequestException || ex is TaskCanceledException) && !http.RequestAborted.IsCancellationRequested)
        {
            // سرویس Identity در دسترس نیست: بسته می‌ماند (fail-closed) ولی پیام روشن به کاربر داده می‌شود.
            _logger.LogError(ex, "Identity authorization service is unreachable for {Path}", http.Request.Path);
            context.Result = Error(StatusCodes.Status503ServiceUnavailable, EResponseStatusCode.InternalServerError,
                "سرویس احراز هویت در دسترس نیست؛ چند لحظه بعد دوباره تلاش کنید.");
            return;
        }
        if (access is null)
        {
            context.Result = Error(StatusCodes.Status401Unauthorized, EResponseStatusCode.UnAuthorized, "نشست نامعتبر است؛ دوباره وارد شوید.");
            return;
        }

        if (_anyOfKeys.Length > 0 && !_anyOfKeys.Any(access.Has))
        {
            _logger.LogWarning("Facility permission denied. User {UserId} lacks any of [{Keys}] for {Path}",
                access.PanelUserId, string.Join(", ", _anyOfKeys), http.Request.Path);
            context.Result = Error(StatusCodes.Status403Forbidden, EResponseStatusCode.Forbidden, "به این بخش دسترسی ندارید.");
            return;
        }

        http.Items[FacilityCurrentUserAccessor.HttpContextKey] = FacilityPanelUser.From(access);
    }

    /// <summary>همان قالب BaseMessageResponse (isSuccess، statusCode، message، data).</summary>
    private static ObjectResult Error(int httpStatus, EResponseStatusCode code, string message)
    {
        var body = MessageResponse.GenerateMessageResponse<object?>(code, null);
        body.Message = message;
        return new ObjectResult(body) { StatusCode = httpStatus };
    }
}

/// <summary>کاربر جاری Handlerها از HttpContext (که فیلتر بالا گذاشته).</summary>
public sealed class FacilityCurrentUserAccessor : IFacilityCurrentUser
{
    public const string HttpContextKey = "__FacilityPanelUser";

    private readonly IHttpContextAccessor _accessor;

    public FacilityCurrentUserAccessor(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public FacilityPanelUser Value =>
        _accessor.HttpContext?.Items[HttpContextKey] as FacilityPanelUser
        ?? throw new InvalidOperationException("Endpoint باید [RequireFacilityPermission] داشته باشد.");

    /// <summary>کاربر سراسری با همهٔ کلیدهای Facility؛ فقط برای FacilityPanel:BypassPermissions.</summary>
    public static readonly FacilityPanelUser BypassUser = FacilityPanelUser.From(new PanelAccess(
        0, "bypass", "کاربر آزمایشی (بدون Identity)", "000", null, null, PanelScopeType.Global, null,
        new HashSet<string>(typeof(FacilityPermissionKeys).GetFields().Select(f => (string)f.GetValue(null)!), StringComparer.OrdinalIgnoreCase)));

    /// <summary>دور زدن Identity فقط وقتی تنظیم روشن است و محیط Production نیست.</summary>
    public static bool BypassEnabled(IConfiguration configuration, IWebHostEnvironment environment) =>
        configuration.GetValue<bool>("FacilityPanel:BypassPermissions") && !environment.IsProduction();
}
