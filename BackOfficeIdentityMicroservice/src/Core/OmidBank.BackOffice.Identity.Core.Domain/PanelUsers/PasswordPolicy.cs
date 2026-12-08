namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

/// <summary>
/// Template: سیاست قابل تنظیم رمز (مثل <c>Policies</c> در پروژه Order) به‌جای عدد ثابت در کد. لایه Application آن را
/// از تنظیمات می‌سازد. <see cref="MaxAge"/> خالی یعنی رمز منقضی نمی‌شود.
/// </summary>
public sealed record PasswordPolicy(TimeSpan? MaxAge)
{
    /// <summary>پیش‌فرض بانکی: هر ۹۰ روز.</summary>
    public static PasswordPolicy Default { get; } = new(TimeSpan.FromDays(90));

    public bool IsExpired(DateTime changedAt, DateTime now) => MaxAge is { } age && now - changedAt >= age;
}
