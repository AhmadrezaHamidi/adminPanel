using MediatR;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.PanelUsers;

public sealed record RevokePanelUserSessionsCommand(Guid Id) : IRequest<Result<int>>;
