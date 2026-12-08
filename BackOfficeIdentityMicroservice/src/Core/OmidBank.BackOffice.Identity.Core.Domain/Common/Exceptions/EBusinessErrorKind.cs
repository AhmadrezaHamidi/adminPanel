namespace OmidBank.BackOffice.Identity.Core.Domain.Common.Exceptions;

/// <summary>دسته خطای دامنه.</summary>
public enum EBusinessErrorKind
{
    /// <summary>ورودی درست است ولی یک قاعده کسب‌وکار عملیات را رد کرد (مثلاً کاربر غیرفعال).</summary>
    Rejected = 1,

    /// <summary>خود ورودی نامعتبر است (مثلاً کد ملی یا شماره موبایل غلط).</summary>
    Invalid = 2
}
