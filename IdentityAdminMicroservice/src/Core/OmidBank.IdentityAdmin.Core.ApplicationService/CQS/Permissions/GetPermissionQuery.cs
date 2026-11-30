using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Permissions;

public sealed record GetPermissionQuery(Guid Id) : IRequest<Result<PermissionResponse>>;
