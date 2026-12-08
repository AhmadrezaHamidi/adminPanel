using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Authentication.Request;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Authentication;

public sealed record ChangeMyPasswordCommand(ChangeMyPasswordRequest Request) : IRequest<Result<bool>>;
