// این فایل در کدهای ارسالی نبود؛ از OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs) بازنویسی شد تا پروژه Build شود.

using Microsoft.AspNetCore.Builder;

namespace OmidBank.Common.Observability.Middlewares;

public static class MiddlewareExtension
{
    public static IApplicationBuilder ExtendMiddlewares(this IApplicationBuilder builder) =>
        builder.UseMiddleware<CryptographyMiddleware>().UseMiddleware<RequestSummaryMiddleware>();
}
