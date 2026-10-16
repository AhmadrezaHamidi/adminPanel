using AdminPanel.E2E.Abilities;
using AdminPanel.E2E.Abilities.Database;
using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Screenplay;
using static AdminPanel.E2E.Abilities.CallThePanelApi;

namespace AdminPanel.E2E.Tasks;

/// <summary>تعریف کاربر پنل با نقش و دامنه (Identity).</summary>
public sealed class CreatePanelUser(PanelUserBuilder user) : TracedTask
{
    public static CreatePanelUser From(PanelUserBuilder user) => new(user);

    protected override string Title(Actor actor) => $"تعریف کاربر «{user.UserName}»";

    protected override Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
        => api.Post($"{Admin}/UserManagement/PanelUsers", user.ToRequest());

    protected override void Remember(Actor actor, ApiResponse response, DatabaseChanges changes)
    {
        var inserted = changes.InsertedInto("identity.PanelUser").FirstOrDefault();
        if (inserted is not null)
            actor.Remember(Notes.PanelUserId, int.Parse(inserted.Key));
    }
}

/// <summary>فعال/غیرفعال کردن کاربر.</summary>
public sealed class SetPanelUserActive(bool isActive) : TracedTask
{
    public static SetPanelUserActive Deactivate() => new(false);
    public static SetPanelUserActive Activate() => new(true);

    protected override string Title(Actor actor) => $"{(isActive ? "فعال" : "غیرفعال")} کردن کاربر {actor.Recall<int>(Notes.PanelUserId)}";

    protected override Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
        => api.Put($"{Admin}/UserManagement/PanelUsers/{actor.Recall<int>(Notes.PanelUserId)}/Active", new { isActive });
}

/// <summary>خروج اجباری کاربر از همهٔ نشست‌ها.</summary>
public sealed class RevokePanelUserSessions : TracedTask
{
    public static RevokePanelUserSessions OfRememberedUser() => new();

    protected override string Title(Actor actor) => $"ابطال نشست‌های کاربر {actor.Recall<int>(Notes.PanelUserId)}";

    protected override Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
        => api.Post($"{Admin}/UserManagement/PanelUsers/{actor.Recall<int>(Notes.PanelUserId)}/RevokeSessions");
}

/// <summary>افزودن دلیل در اطلاعات پایه.</summary>
public sealed class AddReason(int type, string title) : TracedTask
{
    public static AddReason OfType(int type, string title) => new(type, title);

    protected override string Title(Actor actor) => $"افزودن دلیل «{title}» (نوع {type})";

    protected override Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
        => api.Post($"{Facility}/BasicInfo/Reasons", new { type, title });

    protected override void Remember(Actor actor, ApiResponse response, DatabaseChanges changes)
    {
        var inserted = changes.InsertedInto("facility.Reasons").FirstOrDefault();
        if (inserted is not null)
            actor.Remember(Notes.ReasonId, int.Parse(inserted.Key));
    }
}

/// <summary>حذف (نرم) دلیل.</summary>
public sealed class RemoveReason : TracedTask
{
    public static RemoveReason Remembered() => new();

    protected override string Title(Actor actor) => $"حذف دلیل {actor.Recall<int>(Notes.ReasonId)}";

    protected override Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
        => api.Delete($"{Facility}/BasicInfo/Reasons/{actor.Recall<int>(Notes.ReasonId)}");
}
