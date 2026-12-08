using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Roles.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Roles;

public sealed record ListRolesQuery(RoleListRequest Request) : IRequest<Result<PagedResponse<RoleResponse>>>;
