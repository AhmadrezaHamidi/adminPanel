using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace OmidBank.BackOffice.Identity.Endpoints.Host.RateLimiting;

/// <summary>
/// Pentest WSTG-AUTH-01/AUTH-03, second line: Kong limits the login steps per IP (gateway/kong/kong.yml); this limits
/// them again inside the service, so a call that reaches it without Kong (open port, wrong route) is not unlimited.
/// The client IP comes from the forwarded-headers middleware: set "ForwardedHeaders:KnownNetworks" to Kong's network,
/// otherwise every user counts as Kong's one IP. A request with no IP (in-process test server) is not limited.
/// </summary>
public static class LoginRateLimit
{
    private static readonly string[] LoginSteps =
    [
        "/api/v1/authentication/captcha",
        "/api/v1/authentication/login",
        "/api/v1/authentication/login/change-password",
        "/api/v1/authentication/login/otp",
        "/api/v1/authentication/login/otp/resend"
    ];

    public static IServiceCollection AddLoginRateLimit(this IServiceCollection services, IConfiguration configuration)
    {
        var perMinute = configuration.GetSection(LoginRateLimitOptions.SectionName).Get<LoginRateLimitOptions>()?.LoginPerMinute
                        ?? new LoginRateLimitOptions().LoginPerMinute;

        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var ip = context.Connection.RemoteIpAddress?.ToString();
                if (perMinute <= 0 || ip is null || !IsLoginStep(context.Request.Path))
                    return RateLimitPartition.GetNoLimiter(string.Empty);

                return RateLimitPartition.GetFixedWindowLimiter(ip, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = perMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                });
            });
            // Logged, not written to the SecurityEvent table: a flood of rejected calls must not become a flood of inserts.
            // The JSON body comes from the error envelope (status code pages); Retry-After says when the window opens.
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

                context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                    .CreateLogger(typeof(LoginRateLimit))
                    .LogWarning("Login rate limit hit by {Ip} on {Path}",
                        context.HttpContext.Connection.RemoteIpAddress, context.HttpContext.Request.Path);
                return ValueTask.CompletedTask;
            };
        });
    }

    /// <summary>Case and a trailing slash are ignored, like the ASP.NET routes (and the Kong route).</summary>
    public static bool IsLoginStep(PathString path)
    {
        var value = path.Value?.TrimEnd('/');
        return value is not null && LoginSteps.Any(step => string.Equals(step, value, StringComparison.OrdinalIgnoreCase));
    }
}
