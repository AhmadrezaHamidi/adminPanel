using OmidBank.BackOffice.Identity.Core.Domain.Branches.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;
using OmidBank.Common.Text;

namespace OmidBank.BackOffice.Identity.Core.Domain.Branches;

/// <summary>
/// شعبهٔ بانک (فهرست مرجع): <see cref="Code"/> یکتا و ثابت، <see cref="Title"/> نام نمایشی مثل «شعبه مرکزی».
/// کد شعبهٔ کاربر پنل باید یکی از شعبه‌های فعال همین فهرست باشد تا محدودهٔ شعبه (Role Scope = Branch) با کد
/// شعبه در سرویس‌های دیگر (مثلاً قرارداد تسهیلات) یکی شود؛ نام شعبهٔ کاربر هم از همین‌جا پر می‌شود.
/// </summary>
public class Branch : AggregateRoot<long>
{
    public const int TitleMaxLength = PanelUser.BranchNameMaxLength;

    public BranchCode Code { get; private set; } = default!;

    public string Title { get; private set; } = default!;

    public bool IsActive { get; private set; }

    /// <summary>برای فیلترها: «001 شعبه مرکزی».</summary>
    public string Display => $"{Code.Value} {Title}";

    public static Branch Register(string? code, string? title, DateTime now) =>
        new()
        {
            Code = BranchCode.OfOptional(code) ?? throw new BranchCodeRequiredException(),
            Title = CleanTitle(title),
            IsActive = true,
            CreatedAt = now,
            ModifiedAt = now
        };

    internal static Branch Reconstitute(long id, Guid businessId, string code, string title, bool isActive,
        DateTime createdAt, DateTime modifiedAt) =>
        new()
        {
            Id = id,
            BusinessId = BusinessIds.Require(businessId),
            Code = BranchCode.Reconstitute(code),
            Title = title,
            IsActive = isActive,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };

    public void ChangeTitle(string? title, DateTime now)
    {
        Title = CleanTitle(title);
        ModifiedAt = now;
    }

    public bool Activate(DateTime now) => SetActive(true, now);

    public bool Deactivate(DateTime now) => SetActive(false, now);

    /// <summary>کاربر جدید یا تغییر کد شعبهٔ کاربر فقط روی شعبهٔ فعال.</summary>
    public void EnsureAcceptsUsers()
    {
        if (!IsActive)
            throw new BranchInactiveException();
    }

    private bool SetActive(bool active, DateTime now)
    {
        if (IsActive == active)
            return false;

        IsActive = active;
        ModifiedAt = now;
        return true;
    }

    private static string CleanTitle(string? title)
    {
        var text = TextRules.Clean(PlainText.Ensure(title));
        if (text is null || text.Length > TitleMaxLength)
            throw new BranchTitleInvalidException();
        return text;
    }
}
