using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelAccess;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Abstractions;
using OmidBank.AdminPanel.Endpoints.WebApi.Controllers.Common;

namespace OmidBank.AdminPanel.Endpoints.WebApi.Controllers.PanelAccess;

/// <summary>
/// For Facility (and the panel menu): the caller's token → user, permission keys and data scope. The token comes as
/// Bearer or cookie and the browser's User-Agent as X-Client-User-Agent (SESS-07 device check).
/// </summary>
[Route("api/v1/panel-access")]
public class PanelAccessController(ISender sender, IRequestContext request) : AdminPanelController
{
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct) =>
        Respond(await sender.Send(new ResolvePanelAccessQuery(request.AccessToken, request.UserAgent), ct));
}
