using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Permissions;

public sealed record CreatePermissionCommand(CreatePermissionRequest Request) : IRequest<Result<PermissionResponse>>;
