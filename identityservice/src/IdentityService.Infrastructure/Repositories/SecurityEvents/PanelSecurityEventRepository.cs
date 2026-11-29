using IdentityService.Domain.Entity.UserManagement.SecurityEvents;
using IdentityService.Infrastructure.Contexts;

namespace IdentityService.Infrastructure.Repositories.SecurityEvents;

/// <summary>LOG-03: فقط Add و خواندن؛ متدی برای ویرایش یا حذف وجود ندارد.</summary>
public sealed class PanelSecurityEventRepository : IPanelSecurityEventRepository
{
    private const int MaxPageSize = 100;
    private readonly ApplicationDBContext _db;

    public PanelSecurityEventRepository(ApplicationDBContext db) => _db = db;

    public async Task AddAsync(PanelSecurityEventEntity securityEvent, CancellationToken cancellationToken)
    {
        _db.PanelSecurityEvent.Add(securityEvent);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<(List<PanelSecurityEventEntity> Items, int Total)> SearchAsync(PanelSecurityEventFilter filter, CancellationToken cancellationToken)
    {
        var query = _db.PanelSecurityEvent.AsNoTracking();

        if (filter.PanelUserId is { } userId)
            query = query.Where(e => e.PanelUserId == userId);
        if (!string.IsNullOrWhiteSpace(filter.UserName))
        {
            var userName = filter.UserName.Trim();
            query = query.Where(e => e.UserName == userName);
        }
        if (filter.EventType is { } type)
            query = query.Where(e => e.EventType == type);
        if (filter.Success is { } success)
            query = query.Where(e => e.Success == success);
        if (filter.From is { } from)
            query = query.Where(e => e.CreatedAt >= from);
        if (filter.To is { } to)
        {
            var end = to.TimeOfDay == TimeSpan.Zero ? to.Date.AddDays(1) : to; // فقط تاریخ ← کل همان روز
            query = query.Where(e => e.CreatedAt < end);
        }

        var page = filter.Page <= 0 ? 1 : filter.Page;
        var size = filter.PageSize <= 0 ? 20 : Math.Min(filter.PageSize, MaxPageSize);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(e => e.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
