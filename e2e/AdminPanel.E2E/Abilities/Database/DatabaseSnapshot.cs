namespace AdminPanel.E2E.Abilities.Database;

/// <summary>یک ردیف جدول: کلید (Id یا کلید ترکیبی) و مقدار ستون‌ها. Value Object.</summary>
public sealed record Row(string Table, string Key, IReadOnlyDictionary<string, string?> Columns)
{
    public string? this[string column] => Columns.TryGetValue(column, out var v) ? v : null;
}

/// <summary>عکس لحظه‌ای چند جدول؛ مقایسه‌اش با عکس بعدی «ردگیری» تغییرات است.</summary>
public sealed class DatabaseSnapshot(IReadOnlyDictionary<string, IReadOnlyDictionary<string, Row>> tables)
{
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, Row>> Tables { get; } = tables;

    public static DatabaseSnapshot Merge(params DatabaseSnapshot[] parts)
        => new(parts.SelectMany(p => p.Tables).ToDictionary(t => t.Key, t => t.Value));

    public DatabaseChanges ComparedTo(DatabaseSnapshot after)
    {
        var changes = new List<RowChange>();
        foreach (var table in Tables.Keys.Union(after.Tables.Keys).Order())
        {
            var before = Tables.GetValueOrDefault(table) ?? new Dictionary<string, Row>();
            var now = after.Tables.GetValueOrDefault(table) ?? new Dictionary<string, Row>();

            changes.AddRange(now.Keys.Except(before.Keys).Select(k => RowChange.Inserted(now[k])));
            changes.AddRange(before.Keys.Except(now.Keys).Select(k => RowChange.Deleted(before[k])));
            foreach (var key in before.Keys.Intersect(now.Keys))
            {
                var diff = before[key].Columns.Keys.Union(now[key].Columns.Keys)
                    .Where(c => !IgnoredColumns.Contains(c) && before[key][c] != now[key][c])
                    .ToDictionary(c => c, c => (before[key][c], now[key][c]));
                if (diff.Count > 0)
                    changes.Add(RowChange.Updated(now[key], diff));
            }
        }
        return new DatabaseChanges(changes);
    }

    /// <summary>ستون‌هایی که با هر درخواست عوض می‌شوند و معنای کسب‌وکاری ندارند.</summary>
    private static readonly HashSet<string> IgnoredColumns = ["RowVersion", "ConcurrencyStamp", "LastLoginAt", "LastActivityAt"];
}

public enum ChangeKind { Insert, Update, Delete }

public sealed record RowChange(ChangeKind Kind, Row Row, IReadOnlyDictionary<string, (string? Before, string? After)> Changed)
{
    public static RowChange Inserted(Row row) => new(ChangeKind.Insert, row, new Dictionary<string, (string?, string?)>());
    public static RowChange Deleted(Row row) => new(ChangeKind.Delete, row, new Dictionary<string, (string?, string?)>());
    public static RowChange Updated(Row row, IReadOnlyDictionary<string, (string?, string?)> changed) => new(ChangeKind.Update, row, changed);

    public string Table => Row.Table;
    public string Key => Row.Key;

    public bool ChangedTo(string column, object value)
        => Changed.TryGetValue(column, out var c) && Same(c.After, value);

    internal static bool Same(string? stored, object expected) => expected switch
    {
        bool b => stored is not null && (stored == "1" ? b : stored == "0" ? !b : bool.TryParse(stored, out var s) && s == b),
        _ => string.Equals(stored, Convert.ToString(expected, System.Globalization.CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase),
    };

    public string Describe()
    {
        var detail = Kind == ChangeKind.Update
            ? string.Join(", ", Changed.Select(c => $"{c.Key}: {Short(c.Value.Before)} → {Short(c.Value.After)}"))
            : string.Join(", ", Row.Columns.Where(c => !string.IsNullOrEmpty(c.Value)).Take(10).Select(c => $"{c.Key}={Short(c.Value)}"));
        return $"{Kind.ToString().ToUpperInvariant()} {Table}[{Key}] {detail}";
    }

    private static string Short(string? v) => v is null ? "null" : v.Length > 60 ? v[..60] + "…" : v;
}

/// <summary>مجموعهٔ تغییرات یک گام؛ پرسش‌های خوانا برای Then.</summary>
public sealed class DatabaseChanges(IReadOnlyList<RowChange> changes)
{
    public IReadOnlyList<RowChange> All { get; } = changes;

    public IEnumerable<RowChange> In(string table) => All.Where(c => c.Table == table);
    public IEnumerable<RowChange> InsertedInto(string table) => In(table).Where(c => c.Kind == ChangeKind.Insert);
    public IEnumerable<RowChange> UpdatedIn(string table) => In(table).Where(c => c.Kind == ChangeKind.Update);
    public IEnumerable<RowChange> DeletedFrom(string table) => In(table).Where(c => c.Kind == ChangeKind.Delete);

    public RowChange? Row(string table, object key) => In(table).FirstOrDefault(c => c.Key == Convert.ToString(key, System.Globalization.CultureInfo.InvariantCulture));

    public bool Touched(string table) => In(table).Any();

    public override string ToString() => All.Count == 0 ? "(هیچ ردیفی عوض نشد)" : string.Join(Environment.NewLine, All.Select(c => c.Describe()));
}
