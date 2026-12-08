using MediatR;
using Microsoft.AspNetCore.Mvc;
using OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelAccess;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Abstractions;
using OmidBank.AdminPanel.Endpoints.WebApi.Controllers.Common;

namespace OmidBank.AdminPanel.Endpoints.WebApi.Controllers.PanelAccess;

/// <summary>
/// For the other services (OmidBank.AdminPanel.Client) and the panel menu: the caller's session → user, permission keys
/// and data scope. The session id comes only in the session cookie (services forward the browser's cookie) and the
/// browser's User-Agent as X-Client-User-Agent (SESS-07 device check).
/// </summary>
[Route("api/v1/panel-access")]
public class PanelAccessController(ISender sender, IRequestContext request) : AdminPanelController
{
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct) =>
        Respond(await sender.Send(new ResolvePanelAccessQuery(request.SessionId, request.UserAgent), ct));
}
