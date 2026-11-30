#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace IdentityService.Domain.Entity.UserManagement.SecurityEvents;

/// <summary>
/// LOG-03: عمداً از IBaseGenericRepository ارث نمی‌برد تا Update و Delete نداشته باشد. فقط اضافه و خواندن.
/// </summary>
public interface IPanelSecurityEventRepository
{
    Task AddAsync(PanelSecurityEventEntity securityEvent, CancellationToken cancellationToken);

    Task<(List<PanelSecurityEventEntity> Items, int Total)> SearchAsync(PanelSecurityEventFilter filter, CancellationToken cancellationToken);
}

/// <summary>فیلتر گزارش رویدادها. To شامل کل آن روز است.</summary>
public sealed record PanelSecurityEventFilter(
    int? PanelUserId,
    string? UserName,
    PanelSecurityEventType? EventType,
    bool? Success,
    DateTime? From,
    DateTime? To,
    int Page = 1,
    int PageSize = 20);
