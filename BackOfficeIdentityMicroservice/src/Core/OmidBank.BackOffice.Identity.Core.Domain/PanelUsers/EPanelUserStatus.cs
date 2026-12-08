namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

/// <summary>
/// چرخهٔ عمر کاربر. در دیتابیس عدد ذخیره می‌شود، پس مقدار جدید migration نمی‌خواهد؛ عدد هیچ عضوی را عوض نکنید.
/// فقط <see cref="Active"/> اجازه ورود دارد. انتقال‌ها در <see cref="PanelUser"/> با یک StateMachine کنترل می‌شوند.
/// </summary>
public enum EPanelUserStatus
{
    /// <summary>می‌تواند وارد شود.</summary>
    Active = 1,

    /// <summary>ورود ممنوع (مثلاً پایان همکاری)؛ نشست‌های باز او هم بسته می‌شوند.</summary>
    Inactive = 2,

    /// <summary>تعلیق موقت (مثلاً مدت طولانی وارد نشده)؛ ادمین دوباره فعال می‌کند.</summary>
    Suspended = 3,

    /// <summary>قفل امنیتی (مثلاً رفتار مشکوک)؛ ادمین باز می‌کند.</summary>
    Locked = 4
}
