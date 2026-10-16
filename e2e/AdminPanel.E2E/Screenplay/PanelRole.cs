namespace AdminPanel.E2E.Screenplay;

/// <summary>
/// پنج نقش سیستمی سند (Value Object). هر نقش به یک کاربر نمونهٔ توسعه نگاشت می‌شود
/// (رمز = نام کاربری، کپچا با devValue).
/// </summary>
public sealed record PanelRole(string Key, string PersianTitle, string DevUserName, string Scope)
{
    public static readonly PanelRole Admin = new("admin", "ادمین", "admin", "سراسری");
    public static readonly PanelRole DigitalBranch = new("digital_branch", "شعبهٔ دیجیتال", "digital", "سراسری، فقط مشاهده");
    public static readonly PanelRole BranchUser = new("branch_user", "کاربر شعبه", "branch", "شعبهٔ ۱۵۰۰۰۲");
    public static readonly PanelRole OtherBranchUser = new("branch_user", "کاربر شعبهٔ دیگر", "branch2", "شعبهٔ ۱۵۰۰۰۳");
    public static readonly PanelRole CompanyManager = new("company_manager", "مدیر شرکت", "manager", "شرکت آلفا");
    public static readonly PanelRole OtherCompanyManager = new("company_manager", "مدیر شرکت دیگر", "manager3", "شرکت گاما");
    public static readonly PanelRole CompanyHr = new("company_hr", "منابع انسانی", "hr.alfa", "شرکت آلفا");

    public override string ToString() => PersianTitle;
}
