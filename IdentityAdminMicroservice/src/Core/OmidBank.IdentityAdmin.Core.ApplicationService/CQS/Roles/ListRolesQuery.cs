using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Roles.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Roles;

public sealed record ListRolesQuery(RoleListRequest Request) : IRequest<Result<PagedResponse<RoleResponse>>>;
