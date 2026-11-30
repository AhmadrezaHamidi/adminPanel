using System.Text.RegularExpressions;
using OmidBank.IdentityAdmin.Core.Domain.PanelUsers.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.PanelUsers;

/// <summary>Login name of a panel user. Pentest WSTG-AUTH-08: default, guessable names are refused.</summary>
public sealed partial record UserName
{
    public const int MaxLength = 50;

    /// <summary>Compared case-insensitively and without <c>. - _</c>, so <c>Super_Admin</c> is refused as well.</summary>
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "administrator", "superadmin", "superuser", "root", "sa", "sysadmin", "system",
        "adminpanel", "paneladmin", "webadmin", "test", "user", "guest", "manager", "operator", "support"
    };

    private UserName(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>Lower-case form: the unique key, so <c>Ali</c> and <c>ali</c> are one user.</summary>
    public string Normalized => Normalize(Value);

    public static UserName Of(string? value)
    {
        var name = (value ?? string.Empty).Trim();
        if (!Pattern().IsMatch(name))
            throw new UserNameInvalidException();
        if (IsReserved(name))
            throw new UserNameReservedException();

        return new UserName(name);
    }

    /// <summary>Stored names are not checked again: an old <c>admin</c> must still load so it can be renamed.</summary>
    public static UserName Reconstitute(string value) => new(value);

    public static string Normalize(string value) => value.Trim().ToLowerInvariant();

    public static bool IsReserved(string value) =>
        Reserved.Contains(value.Replace(".", string.Empty).Replace("-", string.Empty).Replace("_", string.Empty));

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Za-z0-9._-]{3,50}$")]
    private static partial Regex Pattern();
}
