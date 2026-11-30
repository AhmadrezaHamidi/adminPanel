using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.SecurityEvents;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.AdminPanel.Endpoints.WebApi.Controllers.Common;
using OmidBank.AdminPanel.Endpoints.WebApi.Security;

namespace OmidBank.AdminPanel.Endpoints.WebApi.Controllers.SecurityEvents;

/// <summary>Read-only: the security event log has no edit or delete (pentest WSTG-LOG).</summary>
[Route("api/v1/security-events")]
public class SecurityEventsController(ISender sender) : AdminPanelController
{
    [PanelAuthorize(PanelPermissionKeys.SecurityEventsRead)]
    [HttpGet("")]
    public async Task<IActionResult> List([FromQuery] SecurityEventListRequest request, CancellationToken ct) =>
        Respond(await sender.Send(new ListSecurityEventsQuery(request), ct));
}
