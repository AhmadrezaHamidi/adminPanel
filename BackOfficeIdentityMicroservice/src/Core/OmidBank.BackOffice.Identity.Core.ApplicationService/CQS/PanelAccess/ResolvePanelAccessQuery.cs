using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelAccess;

public sealed record ResolvePanelAccessQuery(string? SessionId, string? UserAgent) : IRequest<Result<PanelAccessResponse>>;
