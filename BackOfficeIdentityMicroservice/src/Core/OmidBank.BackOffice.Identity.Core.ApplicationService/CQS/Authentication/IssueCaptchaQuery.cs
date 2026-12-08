using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Authentication;

public sealed record IssueCaptchaQuery : IRequest<Result<CaptchaResponse>>;
