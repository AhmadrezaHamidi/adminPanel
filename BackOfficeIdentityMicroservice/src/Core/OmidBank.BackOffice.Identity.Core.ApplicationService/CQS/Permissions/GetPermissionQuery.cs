using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Permissions;

public sealed record GetPermissionQuery(Guid Id) : IRequest<Result<PermissionResponse>>;
