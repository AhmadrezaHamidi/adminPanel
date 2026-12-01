namespace OmidBank.AdminPanel.Core.Domain.Approvals;

/// <summary>وضعیت درخواست تأیید دو مرحله‌ای (Maker-Checker).</summary>
public enum EApprovalStatus
{
    /// <summary>ثبت شده، منتظر نفر دوم.</summary>
    Pending = 1,

    /// <summary>نفر دوم تأیید کرد؛ هنوز اعمال نشده.</summary>
    Approved = 2,

    /// <summary>نفر دوم رد کرد (با علت).</summary>
    Rejected = 3,

    /// <summary>تغییر اعمال شد؛ وضعیت پایانی.</summary>
    Applied = 4,

    /// <summary>درخواست‌دهنده پیش از تصمیم لغو کرد.</summary>
    Cancelled = 5,

    /// <summary>مهلت تصمیم تمام شد.</summary>
    Expired = 6
}
