using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityManagement.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityManagement.Infrastructure.Configuration.Companies;

public sealed class BalanceDocumentEntityConfiguration : IEntityTypeConfiguration<BalanceDocumentEntity>
{
    public void Configure(EntityTypeBuilder<BalanceDocumentEntity> e)
    {
        e.ToTable("BalanceDocuments", Schema);
        e.Property(x => x.Month).HasMaxLength(7).IsUnicode(false);
        e.Property(x => x.Description).HasMaxLength(500);
        e.HasOne<CompanyEntity>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<ReasonEntity>().WithMany().HasForeignKey(x => x.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.CompanyId, x.Month });
    }
}
