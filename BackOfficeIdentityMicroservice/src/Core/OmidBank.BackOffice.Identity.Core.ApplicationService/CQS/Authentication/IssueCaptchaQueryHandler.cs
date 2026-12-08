using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

public sealed class IssueCaptchaQueryHandler(ICaptchaIssuer issuer)
    : IRequestHandler<IssueCaptchaQuery, Result<CaptchaResponse>>
{
    public async Task<Result<CaptchaResponse>> Handle(IssueCaptchaQuery query, CancellationToken cancellationToken) =>
        Result<CaptchaResponse>.Success(await issuer.IssueAsync(cancellationToken));
}
