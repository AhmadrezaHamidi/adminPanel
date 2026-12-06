using System.Security.Cryptography;

namespace OmidBank.AdminPanel.Infrastructure.Services.Passwords;

/// <summary>
/// Adapter for the previous Identity's hash: PBKDF2-SHA256 stored as "iterations.salt.hash" (base64), the format of
/// OmidBank.Common.Helper.Hashing.Cryptography as rebuilt in this repo's main branch (tools/OmidBank.Common.Local).
/// Check it against the bank's real Cryptography.Verify before release; if it differs, only this class changes
/// (or its body becomes <c>Cryptography.Verify(password, legacyHash)</c>). A hash in another format never matches.
/// </summary>
public sealed class Pbkdf2LegacyPasswordVerifier : ILegacyPasswordVerifier
{
    /// <summary>A stored hash with more rounds than this is refused, so one row cannot tie up the CPU.</summary>
    private const int MaxIterations = 1_000_000;

    public bool Verify(string password, string legacyHash)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(legacyHash))
            return false;

        var parts = legacyHash.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations) || iterations is < 1 or > MaxIterations)
            return false;

        try
        {
            var salt = Convert.FromBase64String(parts[1]);
            var expected = Convert.FromBase64String(parts[2]);
            if (expected.Length == 0)
                return false;

            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
