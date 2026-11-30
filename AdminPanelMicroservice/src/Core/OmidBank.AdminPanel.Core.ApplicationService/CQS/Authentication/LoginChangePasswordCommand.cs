using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

public sealed record LoginChangePasswordCommand(LoginChangePasswordRequest Request) : IRequest<Result<LoginResponse>>;
