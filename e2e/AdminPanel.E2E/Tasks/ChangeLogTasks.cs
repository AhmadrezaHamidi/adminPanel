using AdminPanel.E2E.Abilities;
using AdminPanel.E2E.Screenplay;
using static AdminPanel.E2E.Abilities.CallThePanelApi;

namespace AdminPanel.E2E.Tasks;

/// <summary>تلاش برای بازگردانی یک ردیف گزارش تغییرات (US-A4). Q16: فعلاً باید همیشه رد شود.</summary>
public sealed class RestoreChange(long changeLogId, string description) : TracedTask
{
    public static RestoreChange WithId(long changeLogId, string description) => new(changeLogId, description);

    protected override string Title(Actor actor) => $"بازگردانی ردیف گزارش تغییرات {changeLogId}";

    protected override Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
        => api.Post($"{Facility}/ChangeLogs/{changeLogId}/Restore", new { description });
}
