using AdminPanel.E2E.Abilities;
using AdminPanel.E2E.Abilities.Database;
using AdminPanel.E2E.Domain;
using AdminPanel.E2E.Screenplay;
using static AdminPanel.E2E.Abilities.CallThePanelApi;

namespace AdminPanel.E2E.Tasks;

/// <summary>معرفی پرسنل به شرکت انتخاب‌شده (US-E1). شناسهٔ پرسنل تازه در حافظه می‌ماند.</summary>
public sealed class IntroducePersonnel(PersonnelBuilder person, int? companyId) : TracedTask
{
    public static IntroducePersonnel ToTheLoadedCompany(PersonnelBuilder person) => new(person, null);
    public static IntroducePersonnel ToCompany(int companyId, PersonnelBuilder person) => new(person, companyId);

    private int Company(Actor actor) => companyId ?? Notes.CompanyOf(actor);

    protected override string Title(Actor actor) => $"معرفی «{person.FullName}» به شرکت {Company(actor)}";

    protected override Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
        => api.Post($"{Facility}/Companies/{Company(actor)}/Personnel", person.ToRequest());

    protected override void Remember(Actor actor, ApiResponse response, DatabaseChanges changes)
    {
        var inserted = changes.InsertedInto("facility.Personnel").FirstOrDefault();
        if (inserted is null)
            return;
        var ids = Notes.PersonnelOf(actor);
        ids.Add(int.Parse(inserted.Key));
        actor.Remember(Notes.PersonnelIds, ids);
    }
}

/// <summary>تصمیم مدیر شرکت دربارهٔ افراد معرفی‌شده (US-D1).</summary>
public sealed class DecideOnPersonnel(IReadOnlyList<int> personnelIds, bool approve, string? description) : TracedTask
{
    public static DecideOnPersonnel Approve(params int[] personnelIds) => new(personnelIds, true, null);
    public static DecideOnPersonnel Reject(string description, params int[] personnelIds) => new(personnelIds, false, description);

    protected override string Title(Actor actor) => $"{(approve ? "تأیید" : "رد")} پرسنل {string.Join("، ", personnelIds)}";

    protected override async Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
    {
        int? reasonId = null;
        if (!approve)
            reasonId = (await api.Get($"{Facility}/BasicInfo/Reasons?type=5")).Items.FirstOrDefault()?["id"]?.GetValue<int>();
        return await api.Post($"{Facility}/Personnel/Decisions", new { personnelIds, decision = approve ? 1 : 2, reasonId, description });
    }
}

/// <summary>ویرایش نام پرسنل (با rowVersion تازه).</summary>
public sealed class RenamePersonnel(int personnelId, string newName) : TracedTask
{
    public static RenamePersonnel To(int personnelId, string newName) => new(personnelId, newName);

    protected override string Title(Actor actor) => $"ویرایش نام پرسنل {personnelId} به «{newName}»";

    protected override async Task<ApiResponse> Execute(Actor actor, CallThePanelApi api)
    {
        var current = (await api.Get($"{Facility}/Personnel/{personnelId}")).ShouldSucceed("جزئیات پرسنل باید خوانده شود").Data!;
        return await api.Put($"{Facility}/Personnel/{personnelId}", new
        {
            fullName = newName,
            nationalCode = current["nationalCode"]!.ToString(),
            mobile = current["mobile"]!.ToString(),
            personnelCode = current["personnelCode"]!.ToString(),
            hireDate = current["hireDate"]!.ToString(),
            priority = current["priority"]!.GetValue<int>(),
            rowVersion = current["rowVersion"]!.ToString(),
        });
    }
}
