using MediatR;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Authentication;

public sealed record LogoutCommand : IRequest<Result<bool>>;
