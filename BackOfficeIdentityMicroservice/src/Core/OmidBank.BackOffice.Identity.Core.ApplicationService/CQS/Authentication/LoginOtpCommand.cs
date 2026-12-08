using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

public sealed record LoginOtpCommand(LoginOtpRequest Request) : IRequest<Result<LoginResponse>>;
