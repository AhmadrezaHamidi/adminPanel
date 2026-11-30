using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.Permissions;

public sealed record SetActivePermissionCommand(Guid Id, bool IsActive) : IRequest<Result<PermissionResponse>>;
