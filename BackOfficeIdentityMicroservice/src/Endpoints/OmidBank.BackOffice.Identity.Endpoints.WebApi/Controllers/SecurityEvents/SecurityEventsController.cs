using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.Common;
using OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.SecurityEvents;

/// <summary>Read-only: the security event log has no edit or delete (pentest WSTG-LOG).</summary>
[Route("api/v1/security-events")]
public class SecurityEventsController(ISender sender) : BackOfficeIdentityController
{
    [PanelAuthorize(PanelPermissionKeys.SecurityEventsRead)]
    [HttpGet("")]
    public async Task<IActionResult> List([FromQuery] SecurityEventListRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new ListSecurityEventsQuery(request), ct));
}
