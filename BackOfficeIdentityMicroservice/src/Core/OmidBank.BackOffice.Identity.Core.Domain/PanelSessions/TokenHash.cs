using System.Security.Cryptography;
using System.Text;
using OmidBank.BackOffice.Identity.Core.Domain.PanelSessions.Exceptions;

namespace OmidBank.BackOffice.Identity.Core.Domain.PanelSessions;

/// <summary>SHA-256 توکن دسترسی. خود توکن هرگز ذخیره نمی‌شود، پس نشت دیتابیس هیچ نشست زنده‌ای لو نمی‌دهد.</summary>
public sealed record TokenHash
{
    public const int Length = 64;

    private TokenHash(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>توکن خالی <see cref="TokenRequiredException"/> می‌دهد؛ توکن پیش از هش Trim می‌شود.</summary>
    public static TokenHash Of(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            throw new TokenRequiredException();

        return new TokenHash(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim()))));
    }

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره. Domain fix 10: <c>internal</c> است تا فقط لایه EF و تست‌ها (InternalsVisibleTo) آن را صدا بزنند و لایه Application نتواند قواعد ساخت را دور بزند.</summary>
    internal static TokenHash Reconstitute(string value) => new(value);

    public override string ToString() => Value;
}
