namespace OmidBank.Common.Iran;

/// <summary>کد ملی ۱۰ رقمی با رقم کنترل («کد ملی معتبر نیست.» در فیگما).</summary>
public static class NationalCodeRule
{
    public static bool IsValid(string? code)
    {
        if (code is not { Length: 10 } || !code.All(char.IsAsciiDigit) || code.Distinct().Count() == 1) return false;
        var sum = 0;
        for (var i = 0; i < 9; i++) sum += (code[i] - '0') * (10 - i);
        var r = sum % 11;
        var check = code[9] - '0';
        return r < 2 ? check == r : check == 11 - r;
    }
}
