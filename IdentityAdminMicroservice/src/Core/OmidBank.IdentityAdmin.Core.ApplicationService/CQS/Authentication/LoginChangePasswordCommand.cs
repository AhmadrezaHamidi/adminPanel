using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Authentication.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Authentication;

public sealed record LoginChangePasswordCommand(LoginChangePasswordRequest Request) : IRequest<Result<LoginResponse>>;
