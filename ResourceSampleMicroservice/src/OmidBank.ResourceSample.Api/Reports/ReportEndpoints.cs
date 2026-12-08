using System.Security.Claims;
using OmidBank.BackOffice.Identity.Client;

namespace OmidBank.ResourceSample.Api.Reports;

public static class ReportEndpoints
{
    public const string ReadKey = "sample.reports.read";
    public const string WriteKey = "sample.reports.write";

    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1").WithTags("Sample");

        // فقط ورود لازم است (Fallback policy)؛ برای دیدن نتیجهٔ اعتبارسنجی توکن.
        group.MapGet("me", (ClaimsPrincipal user) => new
        {
            userId = user.PanelUserId(),
            userName = user.Identity!.Name,
            scopeType = user.PanelScopeType().ToString(),
            scopeId = user.PanelScopeId(),
            permissions = user.FindAll(PanelClaimTypes.Permission).Select(c => c.Value).Order()
        });

        group.MapGet("reports/branches", async (ClaimsPrincipal user, BranchReportService reports, CancellationToken ct) =>
                TypedResults.Ok(await reports.GetAsync(user.PanelScopeType(), user.PanelScopeId(), ct)))
            .RequirePermission(ReadKey);

        group.MapPost("reports/branches/refresh", async (BranchReportService reports, CancellationToken ct) =>
            {
                await reports.InvalidateAsync(ct);
                return TypedResults.NoContent();
            })
            .RequirePermission(WriteKey);

        return app;
    }
}
