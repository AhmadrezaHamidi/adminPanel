using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;

namespace AdminPanel.E2E.Abilities.Database;

/// <summary>استراتژی گرفتن عکس از دیتابیس یک سرویس (Strategy). هر سرویس پیاده‌سازی خودش را دارد (OCP).</summary>
public interface IDatabaseProbe
{
    string Name { get; }
    Task<DatabaseSnapshot> Snapshot();
    Task<IReadOnlyList<Row>> Query(string table, string where, params (string Name, object Value)[] parameters);
}

/// <summary>Facility روی SQLite (فایل facility-panel.db). فقط‌خواندنی باز می‌شود تا مزاحم سرویس نشود.</summary>
public sealed class FacilitySqliteProbe(string databasePath) : IDatabaseProbe
{
    public string Name => "facility";

    public async Task<DatabaseSnapshot> Snapshot()
    {
        await using var connection = Open();
        var tables = new List<string>();
        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite%' AND name NOT LIKE '__EF%'";
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                tables.Add(reader.GetString(0));
        }

        var result = new Dictionary<string, IReadOnlyDictionary<string, Row>>();
        foreach (var table in tables)
            result[$"{Name}.{table}"] = (await Read(connection, table, null)).ToDictionary(r => r.Key);
        return new DatabaseSnapshot(result);
    }

    public async Task<IReadOnlyList<Row>> Query(string table, string where, params (string Name, object Value)[] parameters)
    {
        await using var connection = Open();
        return await Read(connection, table, where, parameters);
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = databasePath, Mode = SqliteOpenMode.ReadOnly }.ToString());
        connection.Open();
        return connection;
    }

    private async Task<List<Row>> Read(SqliteConnection connection, string table, string? where, params (string Name, object Value)[] parameters)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"SELECT rowid AS __rowid, * FROM \"{table}\"" + (where is null ? "" : $" WHERE {where}");
        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value);
        await using var reader = await cmd.ExecuteReaderAsync();
        return await RowReader.ReadAll(reader, $"{Name}.{table}");
    }
}

/// <summary>Identity روی SQL Server (IdentityDev). فقط جدول‌های مرتبط با کاربر و دسترسی.</summary>
public sealed class IdentitySqlServerProbe(string connectionString) : IDatabaseProbe
{
    private static readonly string[] Tables = ["PanelUser", "PanelUserRole", "PanelUserPermission", "PanelSecurityAuditLog", "Role", "RolePermission", "Person"];

    public string Name => "identity";

    public async Task<DatabaseSnapshot> Snapshot()
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        var result = new Dictionary<string, IReadOnlyDictionary<string, Row>>();
        foreach (var table in Tables)
            result[$"{Name}.{table}"] = (await Read(connection, table, null)).ToDictionary(r => r.Key);
        return new DatabaseSnapshot(result);
    }

    public async Task<IReadOnlyList<Row>> Query(string table, string where, params (string Name, object Value)[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        return await Read(connection, table, where, parameters);
    }

    private async Task<List<Row>> Read(SqlConnection connection, string table, string? where, params (string Name, object Value)[] parameters)
    {
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = $"SELECT * FROM dbo.[{table}]" + (where is null ? "" : $" WHERE {where}");
        foreach (var (name, value) in parameters)
            cmd.Parameters.AddWithValue(name, value);
        await using var reader = await cmd.ExecuteReaderAsync();
        return await RowReader.ReadAll(reader, $"{Name}.{table}");
    }
}

internal static class RowReader
{
    public static async Task<List<Row>> ReadAll(System.Data.Common.DbDataReader reader, string table)
    {
        var rows = new List<Row>();
        var index = 0;
        while (await reader.ReadAsync())
        {
            var columns = new Dictionary<string, string?>();
            string? rowId = null;
            for (var i = 0; i < reader.FieldCount; i++)
            {
                var name = reader.GetName(i);
                var value = reader.IsDBNull(i) ? null : Format(reader.GetValue(i));
                if (name == "__rowid") { rowId = value; continue; }
                columns[name] = value;
            }
            var key = columns.GetValueOrDefault("Id") ?? rowId ?? (index++).ToString(CultureInfo.InvariantCulture);
            rows.Add(new Row(table, key, columns));
        }
        return rows;
    }

    private static string Format(object value) => value switch
    {
        byte[] bytes => Convert.ToBase64String(bytes),
        DateTime d => d.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture),
        bool b => b ? "1" : "0",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };
}
