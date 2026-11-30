using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Roles;

public sealed record GetRoleQuery(Guid Id) : IRequest<Result<RoleDetailResponse>>;
