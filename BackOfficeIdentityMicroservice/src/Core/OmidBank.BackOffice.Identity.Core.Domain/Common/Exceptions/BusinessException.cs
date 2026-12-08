using System.Globalization;
using OmidBank.Common.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;

/// <summary>
/// پایه همه خطاهای دامنه. متن پیام فارسی از <c>Resources/Message.resx</c> می‌آید و هر خطا یک کلاس sealed است که
/// <c>scripts/GenerateMessages.cs</c> تولید می‌کند (آن فایل‌ها را دستی ویرایش نکنید).
/// چون از <see cref="DomainRuleViolationException"/> در OmidBank.Common ارث می‌برد، اگر از لایه Application بیرون
/// برود middleware مشترک پاسخ 409 می‌دهد.
/// </summary>
public abstract class BusinessException : DomainRuleViolationException
{
    protected BusinessException(string message, EBusinessErrorKind kind = EBusinessErrorKind.Rejected)
        : base(message)
    {
        Kind = kind;
    }

    /// <summary>ورودی نامعتبر است یا قاعده کسب‌وکار عملیات را رد کرده؛ لایه Application بر اساس آن کد پاسخ را انتخاب می‌کند.</summary>
    public EBusinessErrorKind Kind { get; }

    /// <summary>پر کردن جای‌خالی‌های پیام (مثل تعداد ثانیه انتظار) با فرهنگ جاری.</summary>
    protected static string Format(string template, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, template, arguments);
}
