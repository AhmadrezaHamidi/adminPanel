using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Roles;

public sealed record SetActiveRoleCommand(Guid Id, bool IsActive) : IRequest<Result<RoleDetailResponse>>;
