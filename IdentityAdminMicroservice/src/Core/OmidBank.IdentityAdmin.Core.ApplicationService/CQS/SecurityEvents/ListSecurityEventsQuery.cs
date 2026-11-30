using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.IdentityAdmin.Core.Contracts.Services.Common.Models;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.IdentityAdmin.Core.Contracts.Services.SecurityEvents.Response;

namespace OmidBank.IdentityAdmin.Core.ApplicationService.CQS.SecurityEvents;

public sealed record ListSecurityEventsQuery(SecurityEventListRequest Request) : IRequest<Result<PagedResponse<SecurityEventResponse>>>;
