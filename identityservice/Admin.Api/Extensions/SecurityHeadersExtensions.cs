namespace Admin.Api.Extensions;

/// <summary>پنتست WSTG-CONF-01 و FILE-11: هدرهای امنیتی و جلوگیری از کش پاسخ‌های حساس.</summary>
public static class SecurityHeadersExtensions
{
    private const string ApiCsp = "default-src 'self'; script-src 'self'; object-src 'none'; frame-ancestors 'none'";
    private const string SwaggerCsp = "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'";

    public static IApplicationBuilder UseSecurityHeaders(this WebApplication app)
    {
        var useHsts = !app.Environment.IsDevelopment();

        return app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                var isSwagger = context.Request.Path.StartsWithSegments("/swagger");

                headers.ContentSecurityPolicy = isSwagger ? SwaggerCsp : ApiCsp;
                headers.XFrameOptions = "DENY";
                headers.XContentTypeOptions = "nosniff";
                headers["Cross-Origin-Resource-Policy"] = "same-origin";
                headers["Cross-Origin-Opener-Policy"] = "same-origin-allow-popups";

                if (!isSwagger)
                {
                    headers.CacheControl = "no-store";
                    headers.Pragma = "no-cache";
                }
                if (useHsts)
                    headers.StrictTransportSecurity = "max-age=31536000; includeSubDomains";

                return Task.CompletedTask;
            });

            await next();
        });
    }
}
