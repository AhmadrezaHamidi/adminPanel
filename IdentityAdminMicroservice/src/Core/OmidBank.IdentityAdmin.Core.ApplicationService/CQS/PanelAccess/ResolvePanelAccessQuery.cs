using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelAccess.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelAccess;

public sealed record ResolvePanelAccessQuery(string? Token, string? UserAgent) : IRequest<Result<PanelAccessResponse>>;
