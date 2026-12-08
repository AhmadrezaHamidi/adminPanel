using Microsoft.EntityFrameworkCore;
using OmidBank.BackOffice.Identity.Core.Contracts.DAL.SecurityEvents;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityEvents.Response;
using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;
using OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.Common;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.Infrastructure.EfSqlServer.Repositories.SecurityEvents;

public class SecurityEventsQueryRepository(AppDbContext dbContext) : ISecurityEventsQueryRepository
{
    public Task<PagedResponse<SecurityEventResponse>> SearchAsync(SecurityEventListRequest request, CancellationToken ct = default)
    {
        var query = dbContext.SecurityEvent.AsNoTracking();
        if (request.Type is { } type)
            query = query.Where(m => m.Type == (byte)type);
        if (request.Success is { } success)
            query = query.Where(m => m.Success == success);
        if (request.PanelUserId is { } userId)
            query = query.Where(m => m.PanelUserId == userId);
        if (request.From is { } from)
            query = query.Where(m => m.OccurredAt >= from);
        if (request.To is { } to)
            query = query.Where(m => m.OccurredAt <= to);
        if (request.Term() is { } term)
            query = query.Where(m => (m.UserName != null && m.UserName.Contains(term)) || (m.IpAddress != null && m.IpAddress.Contains(term)));

        return query
            .OrderByDescending(m => m.OccurredAt)
            .Select(m => new SecurityEventResponse
            {
                Id = m.BusinessId,
                Type = (ESecurityEventType)m.Type,
                Success = m.Success,
                PanelUserId = m.PanelUserId,
                UserName = m.UserName,
                ActorUserId = m.ActorUserId,
                IpAddress = m.IpAddress,
                UserAgent = m.UserAgent,
                Path = m.Path,
                Reason = m.Reason,
                OccurredAt = m.OccurredAt
            })
            .ToPageAsync(request, ct);
    }
}
