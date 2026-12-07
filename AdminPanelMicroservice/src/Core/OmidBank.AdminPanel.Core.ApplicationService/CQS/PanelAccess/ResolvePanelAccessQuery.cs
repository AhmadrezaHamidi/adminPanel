using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.PanelAccess.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelAccess;

public sealed record ResolvePanelAccessQuery(string? SessionId, string? UserAgent) : IRequest<Result<PanelAccessResponse>>;
