using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityManagement.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityManagement.Infrastructure.Configuration.Companies;

public sealed class CompanyCancellationEntityConfiguration : IEntityTypeConfiguration<CompanyCancellationEntity>
{
    public void Configure(EntityTypeBuilder<CompanyCancellationEntity> e)
    {
        e.ToTable("CompanyCancellations", Schema);
        e.HasKey(x => x.CompanyId);
        e.Property(x => x.ReasonTitle).HasMaxLength(100).IsRequired();
        e.Property(x => x.Description).HasMaxLength(1000).IsRequired();
        RegistrarColumn(e.Property(x => x.CancelledBy));
        e.HasOne<ReasonEntity>().WithMany().HasForeignKey(x => x.ReasonId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.LetterFile).WithMany().HasForeignKey(x => x.LetterFileId).OnDelete(DeleteBehavior.Restrict);
    }
}
