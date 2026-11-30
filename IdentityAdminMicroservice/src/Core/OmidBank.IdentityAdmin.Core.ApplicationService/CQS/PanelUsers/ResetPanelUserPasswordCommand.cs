using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.PanelUsers;

public sealed record ResetPanelUserPasswordCommand(ResetPanelUserPasswordRequest Request) : IRequest<Result<PanelUserResponse>>;
