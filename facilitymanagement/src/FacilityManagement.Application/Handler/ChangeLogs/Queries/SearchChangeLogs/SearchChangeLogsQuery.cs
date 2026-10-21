using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.ChangeLogs.Queries.SearchChangeLogs;

public sealed record SearchChangeLogsQuery : FacilityPagedQuery<BaseMessageResponse<FacilityPagedResponse<ChangeLogItemDto>>>
{
    public ChangeLogCategory? Category { get; init; }
    public long? CompanyId { get; init; }
    public int? PanelUserId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}
