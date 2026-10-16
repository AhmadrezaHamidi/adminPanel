using System.Collections.Concurrent;
using System.Text;

namespace AdminPanel.E2E.Reporting;

/// <summary>گزارش کل اجرا (Markdown) که بعد از آخرین سناریو در e2e/out/E2E-Report.md نوشته می‌شود.</summary>
public sealed class RunReport
{
    private readonly ConcurrentQueue<(string Actor, string Scenario, bool Passed, int Calls, int ServerErrors, string Markdown)> _scenarios = new();

    public void Add(ScenarioRecorder recorder, bool passed, string? failure)
        => _scenarios.Enqueue((recorder.Actor, recorder.Scenario, passed, recorder.Calls, recorder.ServerErrors, recorder.Markdown(passed, failure)));

    public string Write(string directory)
    {
        Directory.CreateDirectory(directory);
        var all = _scenarios.ToList();
        var md = new StringBuilder();
        md.AppendLine($"# گزارش سناریوهای E2E — {DateTime.Now:yyyy-MM-dd HH:mm}");
        md.AppendLine();
        md.AppendLine($"**{all.Count(s => s.Passed)}/{all.Count} سناریو موفق** · {all.Sum(s => s.Calls)} درخواست HTTP · {all.Sum(s => s.ServerErrors)} خطای سرور (5xx)");
        md.AppendLine();
        md.AppendLine("| Actor | سناریو | نتیجه | درخواست | 5xx |");
        md.AppendLine("|---|---|---|---|---|");
        foreach (var s in all)
            md.AppendLine($"| {s.Actor} | {s.Scenario} | {(s.Passed ? "✅" : "❌")} | {s.Calls} | {s.ServerErrors} |");
        md.AppendLine();
        foreach (var group in all.GroupBy(s => s.Actor))
        {
            md.AppendLine($"## {group.Key}");
            md.AppendLine();
            foreach (var s in group)
                md.AppendLine(s.Markdown);
        }

        var path = Path.Combine(directory, "E2E-Report.md");
        File.WriteAllText(path, md.ToString(), new UTF8Encoding(false));
        return path;
    }
}
