using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.SecurityEvents;

public sealed record ListSecurityEventsQuery(SecurityEventListRequest Request) : IRequest<Result<PagedResponse<SecurityEventResponse>>>;
