using System.Globalization;

namespace OmidBank.Common.Iran;

/// <summary>Fills a resource template such as a history description with its arguments.</summary>
/// <remarks>قالب منبع مانند شرح تاریخچه را با آرگومان‌های آن پر می‌کند.</remarks>
public static class Texts
{
    public static string Format(string template, params object?[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, template, arguments);
}
