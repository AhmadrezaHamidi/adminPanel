namespace OmidBank.AdminPanel.Core.Domain.PanelUsers;

/// <summary>وضعیت کاربر پنل.</summary>
public enum EPanelUserStatus
{
    /// <summary>می‌تواند وارد شود.</summary>
    Active = 1,

    /// <summary>ورود ممنوع؛ نشست‌های باز او هم بسته می‌شوند.</summary>
    Inactive = 2
}
