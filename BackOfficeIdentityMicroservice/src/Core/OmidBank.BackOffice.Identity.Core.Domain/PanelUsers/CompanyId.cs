using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.Common.Text;

namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

/// <summary>
/// شناسهٔ شرکت در Facility (Domain fix 7). نقش با محدوده شرکت فقط همین شرکت را می‌بیند، پس شناسه یک بار و همین‌جا
/// Trim و بررسی می‌شود، نه به شکل یک string آزاد روی <see cref="PanelUser"/>.
/// </summary>
public sealed record CompanyId
{
    public const int MaxLength = 50;

    private CompanyId(string value)
    {
        Value = value;
    }

    /// <summary>شناسه Trim‌شده؛ در <see cref="AccessScope.ScopeId"/> استفاده می‌شود.</summary>
    public string Value { get; }

    /// <summary>فیلد اختیاری: ورودی خالی <c>null</c> است؛ وگرنه Trim و حداکثر <see cref="MaxLength"/> کاراکتر.</summary>
    public static CompanyId? OfOptional(string? value) =>
        TextRules.Optional(value, MaxLength, () => new CompanyIdTooLongException()) is { } id ? new CompanyId(id) : null;

    /// <summary>بازسازی از دیتابیس؛ هنگام ذخیره بررسی شده. <c>internal</c> برای لایه EF و تست‌ها.</summary>
    internal static CompanyId Reconstitute(string value) => new(value);

    public override string ToString() => Value;
}
