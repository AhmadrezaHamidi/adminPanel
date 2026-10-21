namespace FacilityManagement.Infrastructure.Contexts;

/// <summary>
/// DbContext پنل Facility (مثل IdentityService.Infrastructure.Contexts.ApplicationDBContext).
/// جداول در اسکیمای «panel»؛ تنظیم هر Entity در Configuration/&lt;بخش&gt;/&lt;Entity&gt;Configuration.cs؛ Migrationها در Migrations/.
/// Handlerها این را نمی‌بینند: از Repositoryها (Repositories/&lt;بخش&gt;) و IUnitOfWork استفاده می‌کنند.
/// </summary>
public class FacilityDBContext : DbContext
{
    public FacilityDBContext(DbContextOptions<FacilityDBContext> options) : base(options)
    {
    }

    public DbSet<SchemeEntity> Schemes => Set<SchemeEntity>();

    public DbSet<SchemeSettingsEntity> SchemeSettings => Set<SchemeSettingsEntity>();

    public DbSet<SchemePlanEntity> SchemePlans => Set<SchemePlanEntity>();

    public DbSet<ReasonEntity> Reasons => Set<ReasonEntity>();

    public DbSet<StoredFileEntity> Files => Set<StoredFileEntity>();

    public DbSet<CompanyEntity> Companies => Set<CompanyEntity>();

    public DbSet<BalanceDocumentEntity> BalanceDocuments => Set<BalanceDocumentEntity>();

    public DbSet<PersonnelEntity> Personnel => Set<PersonnelEntity>();

    public DbSet<PersonnelImportBatchEntity> PersonnelImports => Set<PersonnelImportBatchEntity>();

    public DbSet<LoanBatchEntity> LoanBatches => Set<LoanBatchEntity>();

    public DbSet<LoanRequestEntity> LoanRequests => Set<LoanRequestEntity>();

    public DbSet<ChangeLogEntity> ChangeLogs => Set<ChangeLogEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => FacilityPanelModel.Configure(modelBuilder);
}
