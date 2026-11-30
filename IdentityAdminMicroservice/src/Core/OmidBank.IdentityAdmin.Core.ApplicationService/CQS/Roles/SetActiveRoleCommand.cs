using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Roles;

public sealed record SetActiveRoleCommand(Guid Id, bool IsActive) : IRequest<Result<RoleDetailResponse>>;
