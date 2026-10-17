using AdminPanel.E2E.Abilities.Database;
using AdminPanel.E2E.Tasks;

namespace AdminPanel.E2E.Questions;

/// <summary>Assertionهای خوانا روی نتیجهٔ کار (پاسخ و تغییرات دیتابیس) برای گام‌های Then.</summary>
public static class OutcomeAssertions
{
    public static Outcome Succeeded(this Outcome outcome)
    {
        outcome.Response.ShouldSucceed(outcome.Title);
        return outcome;
    }

    public static Outcome WasForbidden(this Outcome outcome)
    {
        outcome.Response.ShouldBeForbidden($"{outcome.Title} نباید برای این نقش مجاز باشد");
        outcome.Changes.All.Should().BeEmpty($"{outcome.Title} رد شد؛ نباید دیتابیس عوض شود:{Environment.NewLine}{outcome.Changes}");
        return outcome;
    }

    /// <summary>بیرون از دامنه: 403 یا 404 (سرویس وجود رکورد را لو نمی‌دهد) و دیتابیس دست‌نخورده.</summary>
    public static Outcome WasDeniedOrHidden(this Outcome outcome)
    {
        ((int)outcome.Response.Status).Should().BeOneOf([403, 404], $"{outcome.Title} بیرون از دامنهٔ این بازیگر است — پاسخ: {outcome.Response.Describe()}");
        outcome.Changes.All.Should().BeEmpty($"{outcome.Title} رد شد؛ نباید دیتابیس عوض شود:{Environment.NewLine}{outcome.Changes}");
        return outcome;
    }

    public static Outcome WasRejected(this Outcome outcome)
    {
        outcome.Response.ShouldBeRejected($"{outcome.Title} باید رد شود");
        outcome.Changes.All.Where(c => !c.Table.EndsWith("PanelSecurityAuditLog")).Should()
            .BeEmpty($"{outcome.Title} رد شد؛ نباید دادهٔ کسب‌وکاری عوض شود:{Environment.NewLine}{outcome.Changes}");
        return outcome;
    }

    /// <summary>دقیقاً n ردیف تازه در جدول.</summary>
    public static IReadOnlyList<RowChange> Inserted(this Outcome outcome, string table, int count)
    {
        var rows = outcome.Changes.InsertedInto(table).ToList();
        rows.Should().HaveCount(count, $"{outcome.Title}: انتظار {count} ردیف تازه در {table}{Environment.NewLine}{outcome.Changes}");
        return rows;
    }

    /// <summary>ردیف key در جدول به‌روز شده و ستون column مقدار expected گرفته.</summary>
    public static RowChange UpdatedTo(this Outcome outcome, string table, object key, string column, object expected)
    {
        var row = outcome.Changes.UpdatedIn(table).FirstOrDefault(c => c.Key == Convert.ToString(key, System.Globalization.CultureInfo.InvariantCulture));
        row.Should().NotBeNull($"{outcome.Title}: ردیف {table}[{key}] باید عوض شود{Environment.NewLine}{outcome.Changes}");
        row!.ChangedTo(column, expected).Should().BeTrue($"{outcome.Title}: {table}[{key}].{column} باید {expected} شود — {row.Describe()}");
        return row;
    }

    public static void Wrote(this Outcome outcome, string table)
        => outcome.Changes.Touched(table).Should().BeTrue($"{outcome.Title}: باید در {table} ثبت شود{Environment.NewLine}{outcome.Changes}");

    public static void DidNotTouch(this Outcome outcome, string table)
        => outcome.Changes.Touched(table).Should().BeFalse($"{outcome.Title}: نباید {table} عوض شود{Environment.NewLine}{outcome.Changes}");

    public static string? Value(this RowChange row, string column) => row.Row[column];
}
