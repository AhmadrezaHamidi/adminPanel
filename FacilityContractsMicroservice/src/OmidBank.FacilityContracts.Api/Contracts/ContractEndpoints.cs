using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using OmidBank.BackOffice.Identity.Client;

namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>صفحهٔ «دانلود قرارداد تسهیلات» (کتگوری تسهیلات).</summary>
public static class ContractEndpoints
{
    /// <summary>کلیدهای مجوز؛ باید در BackOfficeIdentity به‌عنوان Permission تعریف و به نقش‌ها داده شوند.</summary>
    public const string ViewKey = "facility.contracts.view";
    public const string DownloadKey = "facility.contracts.download";

    public const string DownloadRateLimit = "contract-downloads";

    public static IEndpointRouteBuilder MapContractEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/v1").WithTags("FacilityContracts");

        group.MapGet("facility-contracts", async ([AsParameters] ContractFilter filter, ClaimsPrincipal user,
                FacilityContractService contracts, CancellationToken ct) =>
                TypedResults.Ok(await contracts.SearchAsync(ScopeOf(user), filter, ct)))
            .RequirePermission(ViewKey);

        group.MapGet("facility-contracts/{id}/file", async Task<IResult> (string id, ClaimsPrincipal user,
                FacilityContractService contracts, CancellationToken ct) =>
                await contracts.OpenAsync(ScopeOf(user), id, user.PanelUserId(), ct) is { } found
                    ? TypedResults.File(found.File, "application/pdf",
                        FacilityContractService.SafeFileName(found.Contract.ContractNumber))
                    : TypedResults.NotFound())
            .RequirePermission(DownloadKey)
            .RequireRateLimiting(DownloadRateLimit);

        group.MapGet("facility-contracts/archive", async Task<IResult> ([AsParameters] ContractFilter filter,
                ClaimsPrincipal user, FacilityContractService contracts, CancellationToken ct) =>
            {
                var (archive, refusal) = await contracts.PrepareArchiveAsync(ScopeOf(user), filter, user.PanelUserId(), ct);
                if (archive is null)
                    return TypedResults.Problem(refusal!.Message, statusCode: StatusCodes.Status400BadRequest);

                return TypedResults.File(await contracts.BuildArchiveAsync(archive, ct), "application/zip",
                    archive.FileName);
            })
            .RequirePermission(DownloadKey)
            .RequireRateLimiting(DownloadRateLimit);

        group.MapGet("facility-contracts/facility-types", async (IFacilityContractSource source, CancellationToken ct) =>
                TypedResults.Ok(await source.FacilityTypesAsync(ct)))
            .RequirePermission(ViewKey);

        // کاربر شعبه فقط شعبهٔ خودش را در فیلتر می‌بیند.
        group.MapGet("facility-contracts/branches", async (ClaimsPrincipal user, IFacilityContractSource source,
                CancellationToken ct) =>
            {
                var scope = ScopeOf(user);
                var branches = await source.BranchesAsync(ct);
                return TypedResults.Ok(branches.Where(b => scope.TryBranchFilter(b.Code, out _))
                    .Select(b => new { b.Code, b.Name, b.Display }).ToList());
            })
            .RequirePermission(ViewKey);

        return app;
    }

    private static ContractScope ScopeOf(ClaimsPrincipal user) =>
        ContractScope.Of(user.PanelScopeType(), user.PanelScopeId());
}
