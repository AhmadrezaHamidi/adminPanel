using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Permissions;

public sealed record ListPermissionsQuery(PermissionListRequest Request) : IRequest<Result<PagedResponse<PermissionResponse>>>;
