using System.Security.Cryptography;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Services.PanelUsers;

/// <summary>A random 12-character temporary password (no look-alike characters) with at least one letter and one digit.</summary>
internal static class TemporaryPassword
{
    private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz";
    private const string Digits = "23456789";

    public static PlainPassword Generate()
    {
        var all = Letters + Digits;
        var chars = new char[12];
        chars[0] = Letters[RandomNumberGenerator.GetInt32(Letters.Length)];
        chars[1] = Digits[RandomNumberGenerator.GetInt32(Digits.Length)];
        for (var i = 2; i < chars.Length; i++)
            chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];

        RandomNumberGenerator.Shuffle(chars.AsSpan());
        return PlainPassword.Of(new string(chars));
    }
}
