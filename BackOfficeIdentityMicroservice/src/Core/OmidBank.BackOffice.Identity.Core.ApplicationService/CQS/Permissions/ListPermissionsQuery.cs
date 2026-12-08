using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Permissions;

public sealed record ListPermissionsQuery(PermissionListRequest Request) : IRequest<Result<PagedResponse<PermissionResponse>>>;
