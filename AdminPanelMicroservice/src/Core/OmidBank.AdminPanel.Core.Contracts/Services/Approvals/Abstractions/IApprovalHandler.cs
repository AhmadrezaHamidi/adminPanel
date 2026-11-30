using OmidBank.AdminPanel.Core.Domain.Approvals;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Abstractions;

/// <summary>
/// اجرای یک عملیات حساس بعد از تأیید نفر دوم (maker-checker). هر handler یک <see cref="Operation"/> دارد و با Scrutor
/// ثبت می‌شود؛ برای عملیات جدید فقط یک کلاس جدید لازم است. خطای کسب‌وکار را با <c>BusinessException</c> اعلام کند.
/// </summary>
public interface IApprovalHandler
{
    /// <summary>کلید عملیات، مثل <c>panel-user.reset-password</c>.</summary>
    string Operation { get; }

    /// <summary>تغییر را روی unit of work جاری اعمال می‌کند (ذخیره با سرویس است). خروجی یک‌بار به تأییدکننده نشان داده می‌شود و ذخیره نمی‌شود.</summary>
    Task<string?> ApplyAsync(ApprovalRequest request, DateTime now, CancellationToken ct);
}
