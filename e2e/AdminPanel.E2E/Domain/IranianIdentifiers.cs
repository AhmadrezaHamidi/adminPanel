namespace AdminPanel.E2E.Domain;

/// <summary>کد ملی ۱۰ رقمی با رقم کنترل معتبر (Value Object).</summary>
public sealed record NationalCode
{
    private NationalCode(string value) => Value = value;

    public string Value { get; }

    public static NationalCode Random()
    {
        while (true)
        {
            var digits = Enumerable.Range(0, 9).Select(_ => System.Random.Shared.Next(10)).ToArray();
            var sum = digits.Select((d, i) => d * (10 - i)).Sum() % 11;
            var check = sum < 2 ? sum : 11 - sum;
            var code = string.Concat(digits) + check;
            if (code.Distinct().Count() > 1)
                return new NationalCode(code);
        }
    }

    /// <summary>کد ملی با رقم کنترل غلط، برای سناریوی منفی.</summary>
    public static string Invalid() => "1234567890";

    public override string ToString() => Value;
}

/// <summary>شناسهٔ ملی ۱۱ رقمی اشخاص حقوقی با رقم کنترل معتبر (Value Object).</summary>
public sealed record LegalNationalId
{
    private static readonly int[] Coefficients = [29, 27, 23, 19, 17, 29, 27, 23, 19, 17];

    private LegalNationalId(string value) => Value = value;

    public string Value { get; }

    public static LegalNationalId Random()
    {
        var digits = Enumerable.Range(0, 10).Select(_ => System.Random.Shared.Next(10)).ToArray();
        digits[0] = System.Random.Shared.Next(1, 10);
        var k = digits[9] + 2;
        var remainder = digits.Select((d, i) => (d + k) * Coefficients[i]).Sum() % 11;
        return new LegalNationalId(string.Concat(digits) + (remainder == 10 ? 0 : remainder));
    }

    public override string ToString() => Value;
}

/// <summary>
/// برچسب اجرا با حروف فارسی؛ نام شرکت و پرسنل فقط حروف فارسی می‌پذیرند ('^[؀-ۿ‌\s]+$')،
/// پس رقم‌ها و حروف لاتین برچسب به حروف فارسی نگاشت می‌شوند و نام هر اجرا یکتا می‌ماند.
/// </summary>
public static class PersianTag
{
    private const string Digits = "ابپتثجچحخد";
    private const string Latin = "رزژسشصضطظعغفقکگلمنوهیآئؤةۀ";

    public static string From(string tag) => string.Concat(tag.Select(c => c switch
    {
        >= '0' and <= '9' => Digits[c - '0'],
        >= 'a' and <= 'z' => Latin[c - 'a'],
        >= 'A' and <= 'Z' => Latin[c - 'A'],
        _ => c,
    }));
}

public static class Iranian
{
    public static string Mobile() => "0912" + System.Random.Shared.Next(1_000_000, 9_999_999);
    public static string AccountNumber() => "0" + System.Random.Shared.NextInt64(100_000_000_000, 999_999_999_999);
}
