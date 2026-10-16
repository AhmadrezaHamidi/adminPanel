using System.Text;
using System.Text.Encodings.Web;
using AdminPanel.E2E.Abilities.Database;
using Xunit.Abstractions;

namespace AdminPanel.E2E.Reporting;

/// <summary>یک رفت‌وبرگشت HTTP برای گزارش.</summary>
public sealed record Exchange(string Actor, string Method, string Path, string? Request, int Status, string Response, long Milliseconds)
{
    public static readonly JsonSerializerOptions JsonOptions = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
}

/// <summary>شنوندهٔ رخدادهای سناریو (Observer). توانایی‌ها فقط به این وابسته‌اند، نه به xunit یا فایل.</summary>
public interface IExchangeRecorder
{
    void Step(string text);
    void Record(Exchange exchange);
    void RecordTrace(string title, DatabaseChanges changes);
}

/// <summary>ضبط یک سناریو: هم خروجی xunit (برای دیدن در IDE) هم بخش سناریو در گزارش کل.</summary>
public sealed class ScenarioRecorder : IExchangeRecorder
{
    private readonly ITestOutputHelper _output;
    private readonly StringBuilder _markdown = new();

    public ScenarioRecorder(string actor, string scenario, ITestOutputHelper output)
    {
        _output = output;
        Actor = actor;
        Scenario = scenario;
        Line($"### {scenario}");
        Line();
    }

    public string Actor { get; }
    public string Scenario { get; }
    public int Calls { get; private set; }
    public int ServerErrors { get; private set; }

    public void Step(string text)
    {
        _output.WriteLine(text);
        Line($"- **{text}**");
    }

    public void Record(Exchange e)
    {
        Calls++;
        if (e.Status >= 500)
            ServerErrors++;
        _output.WriteLine($"    {e.Actor}: {e.Method} {e.Path} → {e.Status} ({e.Milliseconds} ms)");
        if (e.Request is not null)
            _output.WriteLine($"      request : {Short(e.Request, 600)}");
        _output.WriteLine($"      response: {Short(e.Response, 600)}");

        Line($"  - `{e.Method} {e.Path}` · {e.Actor} → **{e.Status}** ({e.Milliseconds} ms)");
        Line("    <details><summary>request / response</summary>");
        Line();
        Line("    ```json");
        Line("    " + Short(e.Request ?? "—", 1500));
        Line("    ```");
        Line("    ```json");
        Line("    " + Short(e.Response, 2000));
        Line("    ```");
        Line("    </details>");
    }

    public void RecordTrace(string title, DatabaseChanges changes)
    {
        _output.WriteLine($"    [DB] {title}:");
        foreach (var line in changes.ToString().Split(Environment.NewLine))
            _output.WriteLine("      " + line);

        Line($"  - 🗄️ ردگیری دیتابیس — {title} ({changes.All.Count} ردیف)");
        if (changes.All.Count == 0)
        {
            Line("    - _هیچ ردیفی عوض نشد_");
            return;
        }
        foreach (var change in changes.All.Take(40))
            Line($"    - `{change.Describe().Replace("`", "'")}`");
    }

    public string Markdown(bool passed, string? failure)
    {
        var head = $"#### {(passed ? "✅" : "❌")} {Scenario}";
        var body = _markdown.ToString().Replace($"### {Scenario}", head);
        return failure is null ? body : body + $"{Environment.NewLine}> ❌ {failure.Replace(Environment.NewLine, " ")}{Environment.NewLine}";
    }

    private void Line(string text = "") => _markdown.AppendLine(text);

    private static string Short(string text, int max)
    {
        var single = text.Replace("\r", " ").Replace("\n", " ");
        return single.Length > max ? single[..max] + "…" : single;
    }
}
