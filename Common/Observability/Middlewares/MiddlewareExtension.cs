// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی) برگردانده شد.

using Microsoft.AspNetCore.Builder;

namespace OmidBank.Common.Observability.Middlewares;

public static class MiddlewareExtension
{
    public static IApplicationBuilder ExtendMiddlewares(this IApplicationBuilder builder) =>
        builder.UseMiddleware<CryptographyMiddleware>().UseMiddleware<RequestSummaryMiddleware>();
}
