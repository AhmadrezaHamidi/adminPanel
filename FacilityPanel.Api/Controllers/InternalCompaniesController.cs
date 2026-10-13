using FacilityPanel.Api.Attributes;
using FacilityService.Api.Attribute;
using FacilityService.Application.AdminPanel.Contracts;
using FacilityService.Application.AdminPanel.Contracts.Internal;
using FacilityService.Application.Common;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace FacilityPanel.Api.Controllers;

/// <summary>سرویس‌به‌سرویس برای Identity (Lookups/Companies در Admin.Api). از Gateway منتشر نشود.</summary>
[Route("Internal/Companies")]
[ApiVersion("2")]
[FacilityAnonymous]
[FacilityInternalApiKey]
[SwaggerTag("داخلی")]
public class InternalCompaniesController(ILogger<InternalCompaniesController> logger) : FacilityPanelControllerBase(logger)
{
    [HttpGet("Lookup")]
    [SwaggerOperation(OperationId = "Internal_CompanyLookup", Summary = "Lookup همهٔ شرکت‌ها برای Identity", Description = "هدر X-Api-Key لازم است.")]
    [SwaggerResponse(200, null, typeof(FacilityBaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>))]
    public async Task<IActionResult> Lookup([FromQuery] string? term, CancellationToken ct)
        => HandleResult(await _mediator.Send(new InternalCompanyLookupQuery(term), ct));
}
