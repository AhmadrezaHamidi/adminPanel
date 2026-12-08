using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Authentication.Request;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Authentication;

public sealed record ChangeMyPasswordCommand(ChangeMyPasswordRequest Request) : IRequest<Result<bool>>;
