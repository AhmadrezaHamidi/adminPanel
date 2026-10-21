using System.Text.Json;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FacilityManagement.Infrastructure.Contexts;

/// <summary>
/// مدل EF پنل: تنظیم هر Entity در Configuration/&lt;بخش&gt;/&lt;Entity&gt;Configuration.cs؛ توضیح ستون‌ها در FacilityPanelComments.
/// </summary>
public static class FacilityPanelModel
{
    public const string Schema = "panel";

    /// <summary>تنظیم مشترک SQL Server (برنامه، dotnet ef و تست‌ها): جدول تاریخچهٔ Migrationها در همان اسکیمای panel.</summary>
    public static void SqlServer(SqlServerDbContextOptionsBuilder sql) => sql
        .MigrationsHistoryTable("__EFMigrationsHistory", Schema)
        .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);

    internal static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    internal static readonly ValueConverter<Registrar, string> RegistrarConverter = new ValueConverter<Registrar, string>(
        v => JsonSerializer.Serialize(v, Json),
        v => JsonSerializer.Deserialize<Registrar>(v, Json)!);

    public static void Configure(ModelBuilder b)
    {
        b.ApplyConfigurationsFromAssembly(typeof(FacilityPanelModel).Assembly,
            t => t.Namespace != null && t.Namespace.StartsWith("FacilityManagement.Infrastructure.Configuration", StringComparison.Ordinal));
        FacilityPanelComments.Apply(b);
    }

    internal static void Versioned<T>(EntityTypeBuilder<T> e) where T : VersionedEntity
    {
        e.Property(x => x.Version).IsConcurrencyToken();
        e.Ignore(x => x.RowVersion);
    }

    internal static void RegistrarColumn(PropertyBuilder<Registrar> p) =>
        p.HasConversion(RegistrarConverter).HasMaxLength(400).IsRequired();

    internal static void JsonList<T>(PropertyBuilder<List<T>> p, int maxLength) =>
        p.HasConversion(
                v => JsonSerializer.Serialize(v, Json),
                v => JsonSerializer.Deserialize<List<T>>(v, Json) ?? new List<T>(),
                new ValueComparer<List<T>>((a, c) => a!.SequenceEqual(c!), v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x)), v => v.ToList()))
            .HasMaxLength(maxLength).IsUnicode(false).IsRequired();
}
