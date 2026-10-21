using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static FacilityManagement.Infrastructure.Contexts.FacilityPanelModel;

namespace FacilityManagement.Infrastructure.Configuration.Loans;

public sealed class LoanRequestDocumentEntityConfiguration : IEntityTypeConfiguration<LoanRequestDocumentEntity>
{
    public void Configure(EntityTypeBuilder<LoanRequestDocumentEntity> e)
    {
        e.ToTable("LoanRequestDocuments", Schema);
        e.HasKey(x => new { x.RequestId, x.FileId });
        e.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileId).OnDelete(DeleteBehavior.Restrict);
    }
}
