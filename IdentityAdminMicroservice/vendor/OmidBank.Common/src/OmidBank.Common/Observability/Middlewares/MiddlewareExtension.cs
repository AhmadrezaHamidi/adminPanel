using Microsoft.AspNetCore.Builder;

namespace OmidBank.Common.Observability.Middlewares;

public static class MiddlewareExtension
{
    public static IApplicationBuilder ExtendMiddlewares(this IApplicationBuilder builder)
    {
        builder
            .UseMiddleware<CryptographyMiddleware>()
            .UseMiddleware<RequestSummaryMiddleware>();
        return builder;
    }
}
