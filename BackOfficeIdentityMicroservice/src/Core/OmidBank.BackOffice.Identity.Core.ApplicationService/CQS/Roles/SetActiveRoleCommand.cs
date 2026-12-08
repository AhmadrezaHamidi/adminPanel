using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Roles.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Roles;

public sealed record SetActiveRoleCommand(Guid Id, bool IsActive) : IRequest<Result<RoleDetailResponse>>;
