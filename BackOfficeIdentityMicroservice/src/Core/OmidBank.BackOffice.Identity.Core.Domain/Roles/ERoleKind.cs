namespace OmidBank.BackOffice.Identity.Core.Domain.Roles;

/// <summary>
/// نقش (تب «مدیریت مجوزها») و گروه (تب «مدیریت گروه‌ها») یک فرم و یک مدل دارند.
/// فقط نقش‌ها در قاعده محدوده داده (Scope) کاربر حساب می‌شوند.
/// </summary>
public enum ERoleKind
{
    /// <summary>نقش؛ در فرم کاربر انتخاب می‌شود.</summary>
    Role = 0,

    /// <summary>گروه؛ از فرم گروه عضو اضافه می‌شود.</summary>
    Group = 1
}
