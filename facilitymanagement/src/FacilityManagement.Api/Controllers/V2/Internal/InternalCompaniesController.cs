namespace FacilityManagement.Api.Controllers.V2.Internal;

/// <summary>سرویس‌به‌سرویس برای Identity (Lookups/Companies در Admin.Api ِ Identity). هدر X-Api-Key لازم است.</summary>
[Route("Internal/Companies")]
[ApiVersion("2")]
[FacilityInternalApiKey]
[SwaggerTag("داخلی")]
public class InternalCompaniesController : BaseFacilityApi
{
    [HttpGet("Lookup")]
    [SwaggerOperation(OperationId = "Internal_CompanyLookup", Summary = "Lookup همهٔ شرکت‌ها برای Identity", Description = "هدر X-Api-Key لازم است.")]
    [SwaggerResponse(200, null, typeof(BaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>))]
    [SwaggerResponse(401)]
    public async Task<IActionResult> Lookup([FromQuery] string? term, CancellationToken ct)
        => BaseResult(await _mediator.Send(new InternalCompanyLookupQuery(term), ct));
}
