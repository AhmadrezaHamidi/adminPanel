using System.Text.Json;
using FacilityService.Application.AdminPanel.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace FacilityService.Infrastructure.AdminPanel;

/// <summary>
/// جداول پنل Facility در اسکیمای «panel». Migrationها: AdminPanel/Migrations؛ اسکریپت DBA: Database/Facility/facility_panel_migrations.sql
/// اگر DbContext فعلی پروژه را ترجیح می‌دهی: DbSetها را اضافه کن و FacilityPanelModel.Configure(modelBuilder) را صدا بزن.
/// </summary>
public class FacilityPanelDbContext(DbContextOptions<FacilityPanelDbContext> options) : DbContext(options), IFacilityPanelDbContext
{
    public DbSet<Scheme> Schemes => Set<Scheme>();
    public DbSet<SchemeSettings> SchemeSettings => Set<SchemeSettings>();
    public DbSet<SchemePlan> SchemePlans => Set<SchemePlan>();
    public DbSet<Reason> Reasons => Set<Reason>();
    public DbSet<StoredFile> Files => Set<StoredFile>();
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<BalanceDocument> BalanceDocuments => Set<BalanceDocument>();
    public DbSet<Personnel> Personnel => Set<Personnel>();
    public DbSet<PersonnelImportBatch> PersonnelImports => Set<PersonnelImportBatch>();
    public DbSet<LoanBatch> LoanBatches => Set<LoanBatch>();
    public DbSet<LoanRequest> LoanRequests => Set<LoanRequest>();
    public DbSet<ChangeLog> ChangeLogs => Set<ChangeLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => FacilityPanelModel.Configure(modelBuilder);
}

public static class FacilityPanelModel
{
    public const string Schema = "panel";

    /// <summary>تنظیم مشترک SQL Server (برنامه، dotnet ef و تست‌ها): جدول تاریخچهٔ Migrationها در همان اسکیمای panel.</summary>
    public static void SqlServer(Microsoft.EntityFrameworkCore.Infrastructure.SqlServerDbContextOptionsBuilder sql) => sql
        .MigrationsHistoryTable("__EFMigrationsHistory", Schema)
        .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly ValueConverter<Registrar, string> RegistrarConverter = new(
        v => JsonSerializer.Serialize(v, Json),
        v => JsonSerializer.Deserialize<Registrar>(v, Json)!);

    public static void Configure(ModelBuilder b)
    {
        b.Entity<Scheme>(e =>
        {
            e.ToTable("Schemes", Schema);
            e.Property(x => x.Code).HasMaxLength(30).IsRequired();
            e.Property(x => x.Title).HasMaxLength(100).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
        });

        b.Entity<SchemeSettings>(e =>
        {
            e.ToTable("SchemeSettings", Schema);
            e.HasKey(x => x.SchemeId);
            e.HasOne<Scheme>().WithOne().HasForeignKey<SchemeSettings>(x => x.SchemeId);
            Versioned(e);
            JsonList(e.Property(x => x.ContractTypes), 50);
            JsonList(e.Property(x => x.MurabahaRates), 200);
            JsonList(e.Property(x => x.RepaymentTermsMonths), 200);
            e.Property(x => x.QardHasanRate).HasPrecision(5, 2);
            e.Property(x => x.SalaryFromSepahMultiplierYes).HasPrecision(5, 2);
            e.Property(x => x.SalaryFromSepahMultiplierNo).HasPrecision(5, 2);
            e.HasMany(x => x.Plans).WithOne().HasForeignKey(p => p.SchemeId).HasPrincipalKey(s => s.SchemeId);
        });

        b.Entity<SchemePlan>(e =>
        {
            e.ToTable("SchemePlans", Schema);
            e.Property(x => x.Rate).HasPrecision(5, 2);
            e.Property(x => x.UsablePercent).HasPrecision(5, 2);
            e.HasIndex(x => new { x.SchemeId, x.ContractType, x.Rate, x.TermMonths }).IsUnique();
            e.Ignore(x => x.Title);
            e.Ignore(x => x.ContractTitle);
        });

        b.Entity<Reason>(e =>
        {
            e.ToTable("Reasons", Schema);
            e.Property(x => x.Title).HasMaxLength(100).IsRequired();
            e.HasIndex(x => new { x.Type, x.IsActive, x.SortOrder });
        });

        b.Entity<StoredFile>(e =>
        {
            e.ToTable("Files", Schema);
            e.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(150).IsRequired();
            e.Property(x => x.StorageKey).HasMaxLength(300).IsRequired();
            e.Property(x => x.UploadedBy).HasMaxLength(150).IsRequired();
        });

        b.Entity<Company>(e =>
        {
            e.ToTable("Companies", Schema);
            Versioned(e);
            e.Property(x => x.BalancesVersion).IsConcurrencyToken();
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.NationalId).HasMaxLength(11).IsUnicode(false).IsRequired();
            e.Property(x => x.AgreementNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.AccountNumber).HasMaxLength(24).IsUnicode(false).IsRequired();
            e.Property(x => x.BranchCode).HasMaxLength(50).IsUnicode(false).IsRequired();
            e.Property(x => x.DeleteDescription).HasMaxLength(500);
            RegistrarColumn(e.Property(x => x.Registrar));
            e.HasOne<Scheme>().WithMany().HasForeignKey(x => x.SchemeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AgreementFile).WithMany().HasForeignKey(x => x.AgreementFileId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Cancellation).WithOne().HasForeignKey<CompanyCancellation>(x => x.CompanyId);
            e.HasMany(x => x.Plans).WithOne().HasForeignKey(x => x.CompanyId);
            e.HasMany(x => x.Balances).WithOne().HasForeignKey(x => x.CompanyId);
            e.HasIndex(x => x.BranchCode);
            e.HasIndex(x => x.NationalId);
            e.Ignore(x => x.IsDeleted);
        });

        b.Entity<CompanyPlan>(e =>
        {
            e.ToTable("CompanyPlans", Schema);
            e.HasKey(x => new { x.CompanyId, x.PlanId });
            e.HasOne<SchemePlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<MonthlyBalance>(e =>
        {
            e.ToTable("MonthlyBalances", Schema);
            e.HasKey(x => new { x.CompanyId, x.Month });
            e.Property(x => x.Month).HasMaxLength(7).IsUnicode(false);
            RegistrarColumn(e.Property(x => x.EditedBy));
        });

        b.Entity<CompanyCancellation>(e =>
        {
            e.ToTable("CompanyCancellations", Schema);
            e.HasKey(x => x.CompanyId);
            e.Property(x => x.ReasonTitle).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            RegistrarColumn(e.Property(x => x.CancelledBy));
            e.HasOne<Reason>().WithMany().HasForeignKey(x => x.ReasonId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.LetterFile).WithMany().HasForeignKey(x => x.LetterFileId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<BalanceDocument>(e =>
        {
            e.ToTable("BalanceDocuments", Schema);
            e.Property(x => x.Month).HasMaxLength(7).IsUnicode(false);
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Reason>().WithMany().HasForeignKey(x => x.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.CompanyId, x.Month });
        });

        b.Entity<Personnel>(e =>
        {
            e.ToTable("Personnel", Schema);
            Versioned(e);
            e.Property(x => x.FullName).HasMaxLength(60).IsRequired();
            e.Property(x => x.NationalCode).HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.Mobile).HasMaxLength(11).IsUnicode(false).IsRequired();
            e.Property(x => x.PersonnelCode).HasMaxLength(20).IsUnicode(false).IsRequired();
            e.Property(x => x.RejectReason).HasMaxLength(200);
            e.Property(x => x.DeleteDescription).HasMaxLength(500);
            RegistrarColumn(e.Property(x => x.Registrar));
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DeleteFile).WithMany().HasForeignKey(x => x.DeleteFileId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PersonnelImportBatch>().WithMany().HasForeignKey(x => x.ImportBatchId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.History).WithOne().HasForeignKey(x => x.PersonnelId);
            e.HasIndex(x => new { x.CompanyId, x.Status, x.Priority });
            e.HasIndex(x => new { x.CompanyId, x.NationalCode });
        });

        b.Entity<PersonnelHistory>(e =>
        {
            e.ToTable("PersonnelHistory", Schema);
            e.Property(x => x.Reason).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(1000);
            RegistrarColumn(e.Property(x => x.By));
        });

        b.Entity<PersonnelImportBatch>(e =>
        {
            e.ToTable("PersonnelImports", Schema);
            e.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            e.Property(x => x.ErrorsJson).IsRequired();
            RegistrarColumn(e.Property(x => x.Registrar));
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<LoanBatch>(e =>
        {
            e.ToTable("LoanBatches", Schema);
            e.Property(x => x.BranchCode).HasMaxLength(50).IsUnicode(false).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
            RegistrarColumn(e.Property(x => x.Registrar));
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SchemePlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Requests).WithOne().HasForeignKey(x => x.BatchId);
        });

        b.Entity<LoanRequest>(e =>
        {
            e.ToTable("LoanRequests", Schema);
            Versioned(e);
            e.Property(x => x.BranchCode).HasMaxLength(50).IsUnicode(false).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1200);
            RegistrarColumn(e.Property(x => x.Registrar));
            e.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Personnel>().WithMany().HasForeignKey(x => x.PersonnelId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SchemePlan>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.History).WithOne().HasForeignKey(x => x.RequestId);
            e.HasMany(x => x.Documents).WithOne().HasForeignKey(x => x.RequestId);
            e.HasIndex(x => new { x.Status, x.BranchCode });
            e.HasIndex(x => new { x.CompanyId, x.Status, x.PlanId });
            e.HasIndex(x => new { x.PersonnelId, x.Status });
        });

        b.Entity<LoanRequestHistory>(e =>
        {
            e.ToTable("LoanRequestHistory", Schema);
            e.Property(x => x.Reason).HasMaxLength(200);
            e.Property(x => x.Description).HasMaxLength(1000);
            RegistrarColumn(e.Property(x => x.By));
        });

        b.Entity<LoanRequestDocument>(e =>
        {
            e.ToTable("LoanRequestDocuments", Schema);
            e.HasKey(x => new { x.RequestId, x.FileId });
            e.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ChangeLog>(e =>
        {
            e.ToTable("ChangeLogs", Schema);
            e.Property(x => x.Action).HasMaxLength(100).IsRequired();
            e.Property(x => x.Details).HasMaxLength(2000).IsRequired();
            e.Property(x => x.BranchCode).HasMaxLength(50).IsUnicode(false);
            e.Property(x => x.RestoreKind).HasMaxLength(50).IsUnicode(false);
            RegistrarColumn(e.Property(x => x.User));
            e.HasOne(x => x.Company).WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.CompanyId, x.Id });
            e.HasIndex(x => new { x.BranchCode, x.Id });
            e.HasIndex(x => x.At);
            e.Ignore(x => x.CanRestore);
        });

        FacilityPanelComments.Apply(b);
    }

    private static void Versioned<T>(EntityTypeBuilder<T> e) where T : VersionedEntity
    {
        e.Property(x => x.Version).IsConcurrencyToken();
        e.Ignore(x => x.RowVersion);
    }

    private static void RegistrarColumn(PropertyBuilder<Registrar> p) =>
        p.HasConversion(RegistrarConverter).HasMaxLength(400).IsRequired();

    private static void JsonList<T>(PropertyBuilder<List<T>> p, int maxLength) =>
        p.HasConversion(
                v => JsonSerializer.Serialize(v, Json),
                v => JsonSerializer.Deserialize<List<T>>(v, Json) ?? new List<T>(),
                new ValueComparer<List<T>>((a, c) => a!.SequenceEqual(c!), v => v.Aggregate(0, (h, x) => HashCode.Combine(h, x)), v => v.ToList()))
            .HasMaxLength(maxLength).IsUnicode(false).IsRequired();
}
