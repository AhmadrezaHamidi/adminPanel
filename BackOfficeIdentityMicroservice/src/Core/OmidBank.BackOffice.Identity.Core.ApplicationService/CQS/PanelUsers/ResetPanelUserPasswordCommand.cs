using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelUsers.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.PanelUsers;

public sealed record ResetPanelUserPasswordCommand(ResetPanelUserPasswordRequest Request) : IRequest<Result<PanelUserResponse>>;
