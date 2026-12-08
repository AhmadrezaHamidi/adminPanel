using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.SecurityEvents;

public sealed record ListSecurityEventsQuery(SecurityEventListRequest Request) : IRequest<Result<PagedResponse<SecurityEventResponse>>>;
