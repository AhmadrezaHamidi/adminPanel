namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

/// <summary>
/// Unique and valid values. The database lives as long as the test run, so a counter keeps tests apart without
/// cleaning tables (the security event table cannot be cleaned: it is append-only).
/// </summary>
public static class TestData
{
    public const string TemporaryPassword = "Temp1234pass";
    public const string Password = "Perm1234pass";

    private static int _counter;

    public static int Next() => Interlocked.Increment(ref _counter);

    public static string UserName(string prefix = "user") => $"{prefix}.{Next()}";

    public static string Title(string prefix) => $"{prefix} {Next()}";

    /// <summary>0935 + 7 digits: never the seeded admin's 0912 number.</summary>
    public static string Mobile() => $"0935{Next():D7}";

    /// <summary>A national code with a right check digit (see NationalCode.IsValid).</summary>
    public static string NationalCode()
    {
        var body = $"2{Next():D8}";
        var sum = 0;
        for (var i = 0; i < 9; i++)
            sum += (body[i] - '0') * (10 - i);

        var remainder = sum % 11;
        return body + (remainder < 2 ? remainder : 11 - remainder);
    }
}
