using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Permissions.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Permissions;

public sealed record GetPermissionQuery(Guid Id) : IRequest<Result<PermissionResponse>>;
