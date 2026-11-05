using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityManagement.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityManagement.Infrastructure.Configuration.Loans;

public sealed class LoanBatchEntityConfiguration : IEntityTypeConfiguration<LoanBatchEntity>
{
    public void Configure(EntityTypeBuilder<LoanBatchEntity> e)
    {
        e.ToTable("LoanBatches", Schema);
        e.Property(x => x.BranchCode).HasMaxLength(50).IsUnicode(false).IsRequired();
        e.Property(x => x.Description).HasMaxLength(1000);
        RegistrarColumn(e.Property(x => x.Registrar));
        e.HasOne<CompanyEntity>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<SchemePlanEntity>().WithMany().HasForeignKey(x => x.PlanId).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Requests).WithOne().HasForeignKey(x => x.BatchId);
    }
}
